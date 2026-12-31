using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Machine = Hearth.Kernel.Vm.Vm;

namespace Hearth.Kernel.Embers;

/// <summary>
/// One Ember attached to one entity: its component, its frame of variables and node outputs, and the
/// nodes it put in the reactive graph. The same compiled Ember serves every instance of it. It is the
/// host its chunks act through: what they log goes to the chronicle, and what they emit is raised.
/// </summary>
public sealed class EmberInstance : IEmberHost
{
    /// <summary>The most events one Ember may emit in a tick. Two Embers that emit at each other stop here, with a typed error.</summary>
    public const int EmitCap = 64;

    private readonly EmberRuntime _runtime;

    private readonly List<SignalNode> _nodes = [];

    private readonly Dictionary<string, SignalNode> _signals = new(StringComparer.Ordinal);

    private readonly List<HearthError> _dormant = [];

    private readonly List<DelayNode> _delays = [];

    /// <summary>The Ember's variables as they stood before the handler that is running started, so its writes can be told apart.</summary>
    private readonly Slot[] _before;

    /// <summary>The variables a handler has written this tick. Until the next tick they show the written value, not the world's, so two handlers in one tick read each other's writes.</summary>
    private readonly bool[] _written;

    private readonly List<(int Port, Slot[] Arguments)> _emitted = [];

    private string? _lastFailure;

    private ulong _fuelTick = ulong.MaxValue;

    private int _emitsThisTick;

    private Result _ordered = Result.Ok();

    internal EmberInstance(CompiledEmber program, ElementId entity, ResidentId actor, EmberRuntime runtime)
    {
        Program = program;
        Entity = entity;
        Actor = actor;
        _runtime = runtime;
        Site = new EmberSite(runtime.World, entity);
        _before = new Slot[program.Variables.Count];
        _written = new bool[program.Variables.Count];
        Frame = new Frame
        {
            Variables = new Slot[program.Variables.Count],
            Nodes = new Slot[program.Delays.Count],
            Functions = program.Functions.Select(static f => f.Chunk).ToArray(),
            Host = this,
            Owner = program.Source.Name,
        };
    }

    public CompiledEmber Program { get; }

    public ElementId Entity { get; }

    /// <summary>The resident the Ember was attached for. Its needs are checked against what the world lets them do.</summary>
    public ResidentId Actor { get; }

    /// <summary>The component this Ember is on the entity. Set when the attach lands.</summary>
    public ElementId Component { get; internal set; }

    public EmberSite Site { get; }

    public Frame Frame { get; }

    /// <summary>What this Ember has left to spend in the current tick, across all of its nodes and handlers.</summary>
    public int FuelLeft => Fuel.Remaining;

    /// <summary>One tick of virtual time, in seconds.</summary>
    internal double TickSeconds => _runtime.TickSeconds;

    internal Fuel Fuel;

    internal bool Live { get; private set; }

    public IReadOnlyList<SignalNode> Nodes => _nodes;

    /// <summary>The signal node with an Ember's name, or null when the Ember declares none by that name.</summary>
    public SignalNode? Signal(string name) => _signals.GetValueOrDefault(name);

    /// <summary>Reads, drives and handlers that found nothing to attach to yet. Each is a typed error, also in the chronicle as a notice.</summary>
    public IReadOnlyList<HearthError> Dormant => _dormant;

    /// <summary>The events this Ember emitted since its log was last cleared, by port number with their arguments. The test runner reads it.</summary>
    public IReadOnlyList<(int Port, Slot[] Arguments)> Emitted => _emitted;

    /// <summary>The Ember's status as the world holds it: empty until an unhandled error lands on it.</summary>
    public string StatusValue => Frame.Variables[Program.Status.Index].Kind == SlotKind.String ? Frame.Variables[Program.Status.Index].AsString! : string.Empty;

    internal void GoLive() => Live = true;

    /// <summary>A need the world withholds: the Ember stays dormant, and the typed error is on record and in the chronicle.</summary>
    internal void ReportDenied(HearthError error) => ReportDormant(error, Program.Source.Name);

    /// <summary>True while the Ember keeps a record of what it emits, which only the test runner asks for.</summary>
    public bool Recording { get; set; }

    /// <summary>Forgets the events recorded so far. A test clears it at each of its when steps.</summary>
    public void ClearEmitted() => _emitted.Clear();

    /// <summary>The current value of one of the Ember's signals, or null before it has evaluated or when there is no such signal.</summary>
    public Value? SignalValue(string name)
    {
        var variable = Program.Variables.FirstOrDefault(v => v.Name == name && v.Kind == ValueKind.Signal);
        if (variable is null)
        {
            return null;
        }

        var slot = Frame.Variables[variable.Index];
        return slot.Kind == SlotKind.None ? null : slot.ToValue();
    }

    internal void Post(Change change) => _runtime.Loop.Post(change, ResidentId.System, LayerId.Session);

    /// <summary>Runs a chunk for this Ember: refreshes what it reads, then spends from this tick's fuel.</summary>
    internal Result<Slot> Run(Chunk chunk, IReadOnlyList<Read> reads) => Run(chunk, reads, default);

    /// <summary>
    /// Runs a chunk for a delay node. A delay node evaluates before the signals it reads, so a signal
    /// already shows its end-of-last-tick value; a field shows the new one, so it is handed the value it
    /// delivered last tick instead, and the node is told when the world has moved on.
    /// </summary>
    internal Result<Slot> Run(Chunk chunk, IReadOnlyList<Read> reads, DelayNode? delayed, Dictionary<int, Slot>? previous)
    {
        Refresh(reads);
        if (delayed is not null && previous is not null && Live && delayed.HandedTick != Frame.Tick)
        {
            delayed.HandedTick = Frame.Tick;
            foreach (var read in reads)
            {
                if (read.Delay is not null || read.Variable is not { } field || field.Kind == ValueKind.Signal)
                {
                    continue;
                }

                var current = Frame.Variables[field.Index];
                if (previous.TryGetValue(field.Index, out var before))
                {
                    Frame.Variables[field.Index] = before;
                    delayed.InputMoved = !before.SameAs(current);
                }

                previous[field.Index] = current;
            }
        }

        return _runtime.Vm.Run(chunk, Frame, ref Fuel);
    }

    /// <summary>Runs a chunk with arguments for its locals, as a test's expressions read their fixtures.</summary>
    internal Result<Slot> Run(Chunk chunk, IReadOnlyList<Read> reads, ReadOnlySpan<Slot> arguments)
    {
        Refresh(reads);
        return _runtime.Vm.Run(chunk, Frame, ref Fuel, arguments);
    }

    internal SignalNode? NodeOf(Read read) => read.Delay is { } delay ? _delays[delay.Index] : read.Variable is { Kind: ValueKind.Signal } signal ? _signals[signal.Name] : null;

    private void Refresh(IReadOnlyList<Read> reads)
    {
        Tick();
        if (!Live)
        {
            return;
        }

        RefreshFields(reads);
    }

    /// <summary>Starts a new tick for this Ember when the world has moved on: fresh fuel and a fresh count of emissions.</summary>
    private void Tick()
    {
        Frame.Tick = _runtime.World.Tick;
        Frame.Now = _runtime.Loop.VirtualSeconds;
        if (_fuelTick != Frame.Tick)
        {
            Fuel = new Fuel(EmberRuntime.DefaultFuel);
            _fuelTick = Frame.Tick;
            _emitsThisTick = 0;

            // A new tick has taken last tick's writes in at its intake, so the world is the reference again.
            Array.Clear(_written);
        }
    }

    /// <summary>Reads the fields a chunk uses from the world into the frame. Signals and delay nodes write their outputs into the frame themselves.</summary>
    private void RefreshFields(IReadOnlyList<Read> reads)
    {
        var component = _runtime.World.GetComponent(Component);
        foreach (var read in reads)
        {
            if (read.Delay is not null || read.Variable is not { } field || field.Kind == ValueKind.Signal || _written[field.Index])
            {
                continue;
            }

            var value = component?.Fields.Get(field.FieldId);
            Frame.Variables[field.Index] = value is null ? Slot.None : Slot.Of(value);
        }
    }

    /// <summary>Everything the Ember's code reads from the world, for a handler, whose reads are not known in advance.</summary>
    private void RefreshAll()
    {
        var component = _runtime.World.GetComponent(Component);
        foreach (var variable in Program.Variables)
        {
            if (variable.Kind is ValueKind.Signal or ValueKind.Param || _written[variable.Index])
            {
                continue;
            }

            var value = component?.Fields.Get(variable.FieldId);
            Frame.Variables[variable.Index] = value is null ? Slot.None : Slot.Of(value);
        }
    }

    /// <summary>
    /// Runs a handler for an event that was raised: its guard first, then its body. The writes the
    /// body made land on the Ember's component at the next intake, through the loop's front door. An
    /// error the body did not recover lands on the status and in the chronicle.
    /// </summary>
    internal void Handle(CompiledHandler handler, ReadOnlySpan<Slot> arguments)
    {
        if (!Live)
        {
            return;
        }

        Tick();
        RefreshAll();
        Frame.Variables.AsSpan().CopyTo(_before);
        if (handler.Guard is not null)
        {
            var guard = _runtime.Vm.Run(handler.Guard, Frame, ref Fuel, arguments);
            if (guard.IsError)
            {
                Fail(guard.Error!);
                return;
            }

            if (!guard.Value.AsBool)
            {
                return;
            }
        }

        var run = _runtime.Vm.Run(handler.Body, Frame, ref Fuel, arguments);
        WriteBack();
        if (run.IsError)
        {
            Fail(run.Error!);
        }
    }

    /// <summary>Runs one of the Ember's functions from outside its code, as a test's when step does.</summary>
    internal Result<Slot> Call(CompiledFunction function, ReadOnlySpan<Slot> arguments)
    {
        Tick();
        RefreshAll();
        Frame.Variables.AsSpan().CopyTo(_before);
        var run = _runtime.Vm.Run(function.Chunk, Frame, ref Fuel, arguments);
        WriteBack();
        if (run.IsError)
        {
            Fail(run.Error!);
        }

        return run;
    }

    /// <summary>Posts every state, output and status the body wrote, so the write lands through the front door.</summary>
    private void WriteBack()
    {
        var variables = Frame.Variables;
        foreach (var variable in Program.Variables)
        {
            if ((variable.Kind is ValueKind.State or ValueKind.Output) && variables[variable.Index].Kind != SlotKind.None && !variables[variable.Index].SameAs(_before[variable.Index]))
            {
                _written[variable.Index] = true;
                Post(new SetField(Component, variable.FieldId, variables[variable.Index].ToValue()));
            }
        }
    }

    /// <summary>
    /// An unhandled error: it lands on the Ember's status and in the chronicle, once for each
    /// distinct message, so a signal that fails every tick does not flood either.
    /// </summary>
    internal void Fail(HearthError error)
    {
        if (!Live || _lastFailure == error.Message)
        {
            return;
        }

        _lastFailure = error.Message;
        Post(new SetField(Component, Program.Status.FieldId, new StringValue(error.Message)));
        Post(new Notice($"[{error.Code}] {error.Message}" + (error.Path is null ? $" on {Program.Source.Name}" : $" at {error.Path}")));
    }

    void IEmberHost.Log(string message)
    {
        Post(new Notice(message));
        _runtime.Logged?.Invoke(message);
    }

    string IEmberHost.NameOf(ElementId resident) => _runtime.World.GetResident(new ResidentId(resident))?.DisplayName ?? resident.ToShortString();

    void IEmberHost.Emit(int port, ReadOnlySpan<Slot> arguments)
    {
        if (!Live)
        {
            return;
        }

        Tick();
        if (++_emitsThisTick > EmitCap)
        {
            Fail(new HearthError(ErrorCode.ExecutionError, $"{Program.Source.Name} emitted more than {EmitCap} events in one tick. They are dropped so the session goes on.", Program.Source.Name));
            return;
        }

        var name = Program.Schema.Events[port].Name;
        if (Recording)
        {
            _emitted.Add((port, arguments.ToArray()));
        }

        _runtime.Raise(Component, name, arguments);
    }

    /// <summary>Builds the Ember's nodes, wires their dependencies, puts them in the graph, and binds its handlers.</summary>
    internal void Build()
    {
        var program = Program;
        foreach (var delay in program.Delays)
        {
            var node = new DelayNode(delay, this);
            _delays.Add(node);
            _nodes.Add(node);
        }

        foreach (var signal in program.Signals)
        {
            var index = signal.Variable.Index;
            var node = new ProgramNode($"{program.Source.Name}.{signal.Name}", signal.Chunk, signal.Reads, this, (ember, value) => ember.Frame.Variables[index] = value);
            _signals[signal.Name] = node;
            _nodes.Add(node);
        }

        foreach (var output in program.Outputs)
        {
            var fieldId = output.FieldId;
            _nodes.Add(new ProgramNode($"{program.Source.Name}.{output.Name}", output.Chunk, output.Reads, this, (ember, value) => ember.Post(new SetField(ember.Component, fieldId, value.ToValue()))));
        }

        foreach (var drive in program.Drives)
        {
            var located = Site.Locate(drive.Type, drive.Member);
            if (located.IsError)
            {
                ReportDormant(located.Error!, $"{drive.Type}.{drive.Member}");
                continue;
            }

            var target = located.Value;
            var convert = Conversion(drive.ValueType, target.Type);
            if (convert is null)
            {
                ReportDormant(new HearthError(ErrorCode.ValidationFailed, $"The drive's expression is a {TypeCatalog.NameOf(drive.ValueType)}, and {drive.Type}.{drive.Member} is a {TypeCatalog.NameOf(target.Type)}.", $"{drive.Type}.{drive.Member}")
                    .WithDetail("expected", TypeCatalog.NameOf(target.Type)).WithDetail("found", TypeCatalog.NameOf(drive.ValueType)), $"{drive.Type}.{drive.Member}");
                continue;
            }

            var holder = target.Holder;
            var fieldId = target.FieldId;
            _nodes.Add(new ProgramNode($"{program.Source.Name}.drive {drive.Type}.{drive.Member}", drive.Chunk, drive.Reads, this, (ember, value) => ember.Post(new SetField(holder, fieldId, convert(value)))));
        }

        foreach (var node in _nodes.OfType<EmberNode>())
        {
            node.Wire();
        }

        foreach (var node in _nodes)
        {
            _runtime.Graph.Add(node);
        }

        // The graph marks nothing dirty before it has derived an evaluation order, so the order comes
        // first, and then only this Ember's nodes start dirty: nothing else has changed for them.
        _ordered = _runtime.Graph.Build();
        if (_ordered.IsOk)
        {
            foreach (var node in _nodes)
            {
                _runtime.Graph.Invalidate(node);
            }
        }

        foreach (var handler in program.Handlers)
        {
            Bind(handler);
        }
    }

    /// <summary>
    /// Binds a handler to the event it listens to. One of the Ember's own events is known from its
    /// schema; a sibling component's is found on the entity, and is a dormant dependency until the
    /// sibling is there.
    /// </summary>
    private void Bind(CompiledHandler handler)
    {
        var signature = handler.Signature;
        if (signature.Type is null)
        {
            _runtime.Listen(Component, signature.Member, handler, this);
            return;
        }

        var found = Site.Event(signature.Type, signature.Member);
        if (found.IsError)
        {
            ReportDormant(found.Error!, signature.Source);
            return;
        }

        var (source, port, parameters) = found.Value;
        if (signature.Parameter is { } parameter)
        {
            if (parameters.Length == 0)
            {
                ReportDormant(new HearthError(ErrorCode.ValidationFailed, $"The event {signature.Source} carries no parameter, and this handler names one.", signature.Source), signature.Source);
                return;
            }

            // A parameter the body never typed takes the event's type here.
            parameter.Type ??= parameters[0];
            if (parameter.Type != parameters[0] && !TypeCatalog.Widens(parameters[0], parameter.Type))
            {
                ReportDormant(new HearthError(ErrorCode.ValidationFailed, $"The event {signature.Source} carries a {TypeCatalog.NameOf(parameters[0])}, and this handler's \"{parameter.Name}\" is a {TypeCatalog.NameOf(parameter.Type)}.", signature.Source)
                    .WithDetail("expected", TypeCatalog.NameOf(parameters[0])).WithDetail("found", TypeCatalog.NameOf(parameter.Type)), signature.Source);
                return;
            }
        }
        else if (parameters.Length != 0)
        {
            ReportDormant(new HearthError(ErrorCode.ValidationFailed, $"The event {signature.Source} carries a {TypeCatalog.NameOf(parameters[0])}, and this handler names no parameter for it.", signature.Source), signature.Source);
            return;
        }

        _runtime.Listen(source, signature.Member, handler, this);
    }

    /// <summary>The error the graph found in this Ember's wiring, such as a cycle the compiler did not see.</summary>
    public HearthError? WiringError => _ordered.IsError ? _ordered.Error : null;

    private void ReportDormant(HearthError error, string what)
    {
        _dormant.Add(error.WithDetail("at", what));
        Post(new Notice(error.Message));
    }

    /// <summary>How a driven value becomes the target's type: as itself, an Int as a Float, or an angle as a turn about the up axis.</summary>
    internal static Func<Slot, Value>? Conversion(FieldType from, FieldType to)
    {
        if (from == to)
        {
            return static value => value.ToValue();
        }

        if (from.Kind == FieldKind.Int && to.Kind == FieldKind.Float)
        {
            return static value => new FloatValue(value.I);
        }

        if (from == FieldType.Angle && to == FieldType.Quaternion)
        {
            // A rotation about the up axis: no tilt, so the quaternion is (0, sin, 0, cos).
            return static value =>
            {
                var half = value.F / 2.0;
                return new QuaternionValue(0, Math.Sin(half), 0, Math.Cos(half));
            };
        }

        return null;
    }
}

/// <summary>
/// Attaches compiled Embers to entities and keeps the graph they run in and the events they listen
/// for. Every write an Ember makes goes through the tick loop's front door, so the chronicle sees
/// it and permissions apply to it.
/// </summary>
public sealed class EmberRuntime
{
    public const int DefaultFuel = 10_000;

    private readonly TickLoop _loop;

    private readonly Machine _vm = new();

    private readonly List<EmberInstance> _instances = [];

    /// <summary>Handlers by the component whose event wakes them and the event's name, in the order they were bound.</summary>
    private readonly Dictionary<(ElementId Component, string Event), List<(CompiledHandler Handler, EmberInstance Instance)>> _listeners = [];

    public EmberRuntime(TickLoop loop)
    {
        _loop = loop;
        _loop.Graph.Bind(loop.World);
    }

    public World World => _loop.World;

    public ReactiveGraph Graph => _loop.Graph;

    public TickLoop Loop => _loop;

    internal Machine Vm => _vm;

    public IReadOnlyList<EmberInstance> Instances => _instances;

    /// <summary>One tick of virtual time, in seconds.</summary>
    public double TickSeconds => 1.0 / TickLoop.TicksPerSecond;

    /// <summary>A line an Ember logged, as the host shows it. The chronicle holds it too.</summary>
    public Action<string>? Logged { get; set; }

    /// <summary>
    /// Attaches an Ember to an entity as a component: registers its schema if the build has not seen
    /// it, checks its needs against the world's policy, evaluates its defaults, adds the component
    /// through the front door, and builds its nodes. A need the world withholds, or a scope of the
    /// catalogue the actor lacks, attaches the Ember dormant: its component is there, the typed error
    /// is on record and in the chronicle, and nothing in it runs until the need is met.
    /// </summary>
    public Result<EmberInstance> Attach(CompiledEmber program, ElementId entity, ResidentId actor)
    {
        var known = World.Schemas.Latest(program.Schema.Name, program.Schema.Major);
        if (known is null)
        {
            var registered = World.Schemas.Register(program.Schema);
            if (registered.IsError)
            {
                return Result<EmberInstance>.Fail(registered.Error!);
            }
        }
        else if (known.Fingerprint != program.Schema.Fingerprint)
        {
            return Result<EmberInstance>.Fail(new HearthError(ErrorCode.Conflict,
                $"{program.Schema.Name} is already registered with other fields. This Ember's text changed its schema, which needs a new minor version.", program.Schema.Name)
                .WithDetail("registered", known.Fingerprint.ToShortString()).WithDetail("compiled", program.Schema.Fingerprint.ToShortString()));
        }

        var instance = new EmberInstance(program, entity, actor, this);
        foreach (var (name, value) in program.Constants)
        {
            instance.Frame.Variables[program.VariableOf(name).Index] = Slot.Of(value);
        }

        foreach (var initialiser in program.Initialisers)
        {
            var run = instance.Run(initialiser.Chunk, initialiser.Reads);
            if (run.IsError)
            {
                return Result<EmberInstance>.Fail(run.Error!);
            }

            instance.Frame.Variables[initialiser.Variable.Index] = run.Value;
        }

        var fields = new Dictionary<int, Value>();
        foreach (var variable in program.Variables.Where(static v => v.Kind != ValueKind.Signal))
        {
            var slot = instance.Frame.Variables[variable.Index];
            fields[variable.FieldId] = slot.Kind == SlotKind.None ? TypeCatalog.Zero(variable.Type) : slot.ToValue();
        }

        var receipt = World.Commit(new AddComponent(entity, program.Schema.Name, program.Schema.Major, fields), actor, LayerId.Session);
        if (receipt.IsError)
        {
            return Result<EmberInstance>.Fail(receipt.Error!);
        }

        instance.Component = receipt.Value.CreatedComponents[0];
        _instances.Add(instance);

        var denied = program.Schema.Needs.Where(need => !World.Grants(actor, need))
            .Select(need => new HearthError(ErrorCode.PermissionDenied, $"{program.Source.Name} needs {need}, which this world withholds. The Ember stays dormant until the need is met.", program.Schema.Name)
                .WithDetail("need", need).WithDetail("scope", need).WithDetail("reason", "policy"))
            .ToArray();
        if (denied.Length > 0)
        {
            foreach (var error in denied)
            {
                instance.ReportDenied(error);
            }

            return instance;
        }

        instance.GoLive();
        instance.Build();
        return instance;
    }

    /// <summary>Removes an Ember's nodes from the graph and its handlers from the events they listen for. Its component stays until something removes it.</summary>
    public void Detach(EmberInstance instance)
    {
        foreach (var node in instance.Nodes)
        {
            Graph.Remove(node);
        }

        foreach (var key in _listeners.Where(pair => pair.Value.Any(b => b.Instance == instance)).Select(static pair => pair.Key).ToArray())
        {
            _listeners[key].RemoveAll(b => b.Instance == instance);
            if (_listeners[key].Count == 0)
            {
                _listeners.Remove(key);
            }
        }

        _instances.Remove(instance);
    }

    internal void Listen(ElementId component, string eventName, CompiledHandler handler, EmberInstance instance)
    {
        if (!_listeners.TryGetValue((component, eventName), out var list))
        {
            list = _listeners[(component, eventName)] = [];
        }

        list.Add((handler, instance));
    }

    /// <summary>
    /// Raises an event of a component. Each handler bound to it is queued on the tick loop's handler
    /// queue, which runs it in the tick's events phase under fuel. Returns how many handlers it woke.
    /// </summary>
    public int Raise(ElementId component, string eventName, ReadOnlySpan<Slot> arguments)
    {
        if (!_listeners.TryGetValue((component, eventName), out var list))
        {
            return 0;
        }

        var woken = 0;
        foreach (var (handler, instance) in list.ToArray())
        {
            var copy = arguments.ToArray();
            _loop.Handlers.Enqueue(0, instance.Program.Source.Name, _ => instance.Handle(handler, copy));
            woken++;
        }

        return woken;
    }
}
