using System.Text.RegularExpressions;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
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

    /// <summary>Where each context value the Ember reads is bound, by the use's index in its frame: the entity that provides it, or empty while nothing does.</summary>
    private readonly ElementId[] _providers;

    /// <summary>The tagged form of each context value as last read from its provider, so a value is parsed only when it changed.</summary>
    private readonly RawValue?[] _contextSeen;

    /// <summary>Why a context value cannot be read, by the use's index: no provider, or one that gives it at another type. Nothing is held for a use that reads.</summary>
    private readonly Dictionary<int, HearthError> _contextErrors = [];

    /// <summary>True once the Ember's nodes are in the graph, from when a moved binding also moves its edges.</summary>
    private bool _built;

    /// <summary>True once every use has been bound once. The first binding reports what is missing, as a later move does.</summary>
    private bool _settled;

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

        // A context value the Ember reads sits in its frame after its variables.
        var slots = program.Variables.Count + program.Uses.Count;
        _providers = new ElementId[slots];
        _contextSeen = new RawValue?[slots];
        Frame = new Frame
        {
            Variables = new Slot[slots],
            MaxElements = program.Variables.Any(static v => v.MaxElements > 0) ? program.Variables.Select(static v => v.MaxElements).ToArray() : null,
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
    public IReadOnlyList<HearthError> Dormant => _contextErrors.Count == 0
        ? _dormant
        : [.. _dormant, .. _contextErrors.OrderBy(static pair => pair.Key).Select(static pair => pair.Value)];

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

    internal void Post(ChangeSet changes) => _runtime.Loop.Post(changes, ResidentId.System, LayerId.Session);

    /// <summary>
    /// The change set that writes a value to a field: the changes to its items when the value is a
    /// list, a dictionary or a bag, so another writer's changes in the same tick land too, and the
    /// whole value for an array and anything else. A body's write starts from the value it read; a
    /// node's from the value in the world as it stands, which is what the node read.
    /// </summary>
    internal ChangeSet Write(ElementId holder, int fieldId, Value after, Value? before = null) =>
        CollectionChanges.Diff(holder, fieldId, before ?? Current(holder, fieldId), after) ?? ChangeSet.Of(new SetField(holder, fieldId, after));

    private Value? Current(ElementId holder, int fieldId) =>
        _runtime.World.FieldsOf(holder)?.Get(fieldId);

    /// <summary>Runs a chunk for this Ember: refreshes what it reads, then spends from this tick's fuel.</summary>
    internal Result<Slot> Run(Chunk chunk, IReadOnlyList<Read> reads) => Run(chunk, reads, default);

    /// <summary>
    /// Runs a chunk, for a node or for a delay node's argument. A delay node evaluates before the
    /// signals it reads, so a signal it delays on already shows its end-of-last-tick value, or none
    /// yet on the first tick; a field shows the new one, so it is handed the value it delivered last
    /// tick instead, and the node is told when the world has moved on. Any other chunk stops on a
    /// read with nothing behind it.
    /// </summary>
    internal Result<Slot> Run(Chunk chunk, IReadOnlyList<Read> reads, DelayNode? delayed, Dictionary<int, Slot>? previous)
    {
        if (delayed is null)
        {
            var ready = Ready(reads);
            if (ready.IsError)
            {
                return Result<Slot>.Fail(ready.Error!);
            }
        }
        else
        {
            Refresh(reads);
        }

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
        var ready = Ready(reads);
        if (ready.IsError)
        {
            return Result<Slot>.Fail(ready.Error!);
        }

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

    /// <summary>Refreshes what a chunk reads, and names the first read with nothing behind it, if any: nothing runs on a value that is not there.</summary>
    private Result Ready(IReadOnlyList<Read> reads)
    {
        Refresh(reads);
        return Missing(reads) is { } missing ? Result.Fail(missing) : Result.Ok();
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
            if (read.Use is { } use)
            {
                RefreshContext(use);
                continue;
            }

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

        foreach (var use in Program.Uses)
        {
            RefreshContext(use);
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
        Frame.Variables.AsSpan(0, _before.Length).CopyTo(_before);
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
        Frame.Variables.AsSpan(0, _before.Length).CopyTo(_before);
        var run = _runtime.Vm.Run(function.Chunk, Frame, ref Fuel, arguments);
        WriteBack();
        if (run.IsError)
        {
            Fail(run.Error!);
        }

        return run;
    }

    /// <summary>
    /// Posts every state, output and status the body wrote, so the write lands through the front door.
    /// A list, a dictionary or a bag goes as the changes to its items, so another writer's changes in
    /// the same tick land too; an array and any other value go whole.
    /// </summary>
    private void WriteBack()
    {
        var variables = Frame.Variables;
        foreach (var variable in Program.Variables)
        {
            if ((variable.Kind is ValueKind.State or ValueKind.Output) && variables[variable.Index].Kind != SlotKind.None && !variables[variable.Index].SameAs(_before[variable.Index]))
            {
                _written[variable.Index] = true;
                Post(Write(Component, variable.FieldId, variables[variable.Index].ToValue()!, _before[variable.Index].ToValue()));
            }
        }
    }

    private int _minted;

    string IEmberHost.MintId() => $"{Component.ToShortString()}#{_minted++}";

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
            _nodes.Add(new ProgramNode($"{program.Source.Name}.{output.Name}", output.Chunk, output.Reads, this, (ember, value) => ember.Post(ember.Write(ember.Component, fieldId, value.ToValue()!))));
        }

        // A provide is derived like an output and posted to the Ember's own entity, where what hangs under it reads the name.
        foreach (var provide in program.Provides)
        {
            var name = provide.Name;
            _nodes.Add(new ProgramNode($"{program.Source.Name}.provide {name}", provide.Chunk, provide.Reads, this, (ember, value) => ember.Post(new ProvideContext(ember.Entity, name, value.ToValue()))));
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
            _nodes.Add(new ProgramNode($"{program.Source.Name}.drive {drive.Type}.{drive.Member}", drive.Chunk, drive.Reads, this, (ember, value) => ember.Post(ember.Write(holder, fieldId, convert(value)))));
        }

        foreach (var node in _nodes.OfType<EmberNode>())
        {
            node.Wire();
        }

        foreach (var node in _nodes)
        {
            _runtime.Graph.Add(node);
        }

        // A use is one graph edge: a change in its provider's context marks what reads the value dirty, and nothing else does.
        foreach (var use in program.Uses)
        {
            if (!_providers[use.Index].IsEmpty)
            {
                Rewire(_providers[use.Index], use, watch: true);
            }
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

        _built = true;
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

    /// <summary>
    /// Binds each context value the Ember reads to its provider: the nearest entity above its own
    /// that provides the name, itself first. A use is one graph edge, so a reader is marked dirty
    /// when its provider's context changes and by nothing else. When a binding moves, the edge moves
    /// with it and what reads the value wakes.
    /// </summary>
    internal void SettleContext()
    {
        var first = !_settled;
        _settled = true;
        List<SignalNode>? woken = null;
        foreach (var use in Program.Uses)
        {
            var before = _providers[use.Index];
            var after = _runtime.World.ContextProvider(Entity, use.Name);
            if (!first && after.Equals(before))
            {
                continue;
            }

            if (_built && !before.IsEmpty)
            {
                Rewire(before, use, watch: false);
            }

            _providers[use.Index] = after;
            _contextSeen[use.Index] = null;
            _contextErrors.Remove(use.Index);
            RefreshContext(use);
            if (_built && !after.IsEmpty)
            {
                Rewire(after, use, watch: true);
            }

            if (_built)
            {
                (woken ??= []).AddRange(Readers(use));
            }
        }

        if (woken is not null)
        {
            foreach (var node in woken)
            {
                _runtime.Graph.Invalidate(node);
            }
        }
    }

    /// <summary>True when a context value can be read: its slot holds a value, not the error of why not.</summary>
    internal bool IsBound(ContextUse use) => Frame.Variables[use.Index].Kind is not (SlotKind.None or SlotKind.Error);

    /// <summary>
    /// Reads a context value into its slot from its provider, parsing the provider's value only when
    /// it changed since the last read. False when nothing can be read: no entity provides the name,
    /// or one provides it at another type than the Ember reads it. Each is a dormant dependency, on
    /// record and in the chronicle once, and held in the slot as the error a read raises.
    /// </summary>
    private bool RefreshContext(ContextUse use)
    {
        var provider = _providers[use.Index];
        var raw = provider.IsEmpty ? null : _runtime.World.ContextValue(provider, use.Name);
        if (raw is null)
        {
            Report(use, Missing(use));
            return false;
        }

        if (raw == _contextSeen[use.Index])
        {
            return true;
        }

        var parsed = ValueJson.Parse(raw.Json, null);
        var value = parsed.IsError ? null : AsType(parsed.Value, use.Type!);
        if (value is null)
        {
            Report(use, Mismatch(use, parsed.IsError ? raw : parsed.Value));
            return false;
        }

        _contextSeen[use.Index] = raw;
        Frame.Variables[use.Index] = Slot.Of(value);
        _contextErrors.Remove(use.Index);
        return true;
    }

    /// <summary>Holds a use's error in its slot, and puts it on record and in the chronicle when it is new.</summary>
    private void Report(ContextUse use, HearthError error)
    {
        Frame.Variables[use.Index] = Slot.Of(error);
        if (_contextErrors.TryGetValue(use.Index, out var known) && known.Message == error.Message)
        {
            return;
        }

        _contextErrors[use.Index] = error;
        Post(new Notice(error.Message));
    }

    /// <summary>The typed error for a use no provider gives: <see cref="ErrorCode.ContextMissing"/>.</summary>
    private HearthError Missing(ContextUse use) =>
        new HearthError(ErrorCode.ContextMissing, $"{Program.Source.Name} reads \"{use.Name}\", and nothing above {_runtime.World.PathOf(Entity)} provides it: no ancestor provides the name, or a closed scope ends the walk first. What reads it waits until something does.", Program.Source.Name)
            .WithDetail("name", use.Name).WithDetail("line", use.At.Line.ToString()).WithDetail("column", use.At.Column.ToString());

    /// <summary>The typed error for a provider that gives a value at another type than the Ember reads it.</summary>
    private HearthError Mismatch(ContextUse use, Value found)
    {
        var where = _runtime.World.PathOf(_providers[use.Index]);
        var given = TypeCatalog.NameOf(ValueChecks.TypeOf(found));
        return new HearthError(ErrorCode.ValidationFailed, $"{where} provides \"{use.Name}\" as a {given}, and {Program.Source.Name} reads it as a {TypeCatalog.NameOf(use.Type!)}.", where)
            .WithDetail("expected", TypeCatalog.NameOf(use.Type!)).WithDetail("found", given);
    }

    /// <summary>
    /// The typed error for the first read with nothing behind it: a context value that is not bound,
    /// or a signal or a delay node with no value because its last evaluation failed. The fault carries
    /// the cause. A sampled read is left alone: it takes what its source has when the reader runs,
    /// which is nothing on the first tick.
    /// </summary>
    internal HearthError? Missing(IReadOnlyList<Read> reads)
    {
        foreach (var read in reads)
        {
            if (read.Use is { } use)
            {
                if (!IsBound(use))
                {
                    return _contextErrors.GetValueOrDefault(use.Index) ?? Missing(use);
                }

                continue;
            }

            if (read.Sampled)
            {
                continue;
            }

            EmberNode? source = read.Delay is { } delay ? _delays[delay.Index]
                : read.Variable is { Kind: ValueKind.Signal } signal && _signals.GetValueOrDefault(signal.Name) is EmberNode node ? node
                : null;
            if (source is not null && !source.HasValue)
            {
                return NoValue(source);
            }
        }

        return null;
    }

    private HearthError NoValue(EmberNode node) => new(node.Status is { } cause ? cause.Code : ErrorCode.ExecutionError,
        $"{node.Name} has no value yet{(node.Status is { } why ? $": {why.Message}" : ": it has not evaluated.")}", Program.Source.Name);

    /// <summary>How a provider's value becomes the type the Ember reads it at: as itself, any reference as a reference, or an Int as a Float. Null when it is of another type.</summary>
    private static Value? AsType(Value value, FieldType type)
    {
        var own = ValueChecks.TypeOf(value);
        return own == type || (own.Kind == FieldKind.Ref && type.Kind == FieldKind.Ref) ? value
            : value is IntValue integer && TypeCatalog.Widens(own, type) ? new FloatValue(integer.Item)
            : null;
    }

    private IEnumerable<EmberNode> Readers(ContextUse use) => _nodes.OfType<EmberNode>().Where(node => node.Inputs.Any(read => read.Use == use));

    /// <summary>Moves the graph edge of a use to a provider, or away from one: what reads the value watches the provider's context, or stops.</summary>
    private void Rewire(ElementId provider, ContextUse use, bool watch)
    {
        var field = new FieldRef(provider, EntitySchema.ContextField);
        foreach (var node in Readers(use))
        {
            if (watch)
            {
                _runtime.Graph.Watch(node, field);
            }
            else
            {
                _runtime.Graph.Unwatch(node, field);
            }
        }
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
public sealed partial class EmberRuntime
{
    public const int DefaultFuel = 10_000;

    private readonly TickLoop _loop;

    private readonly Machine _vm = new();

    private readonly List<EmberInstance> _instances = [];

    /// <summary>Handlers by the component whose event wakes them and the event's name, in the order they were bound.</summary>
    private readonly Dictionary<(ElementId Component, string Event), List<(CompiledHandler Handler, EmberInstance Instance)>> _listeners = [];

    /// <summary>How many attached Embers read a context value. While none does, no change in the world can move a binding.</summary>
    private int _users;

    /// <summary>True when the world changed in a way that may move a context binding: a value provided or withdrawn, a scope closed or opened, or an entity added or removed. Cleared when the bindings settle.</summary>
    private bool _contextMoved;

    /// <summary>True when a component an Ember runs on left the world. The Ember is retired when the bindings settle.</summary>
    private bool _componentGone;

    /// <summary>The programs this runtime has brought up, by the schema each compiles to. A component that arrives later, as an instance's materialised part does, is adopted by the program that names its schema.</summary>
    private readonly Dictionary<(string Schema, int Major), CompiledEmber> _programs = [];

    public EmberRuntime(TickLoop loop)
    {
        _loop = loop;
        _loop.Graph.Bind(loop.World);
        _loop.World.Changed += NoteWorld;
        _loop.AfterIntake += SettleContext;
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
    /// <summary>
    /// Attaches each Ember to every entity that carries its component, as a loaded world's Embers are
    /// brought up. An Ember that nothing carries is no error: it waits in its folder for a component.
    /// The first that would not attach stops the bring-up with its typed error.
    /// </summary>
    public Result<IReadOnlyList<EmberInstance>> AttachAll(IReadOnlyList<CompiledEmber> programs, ResidentId actor)
    {
        foreach (var program in programs)
        {
            _programs[(program.Schema.Name, program.Schema.Major)] = program;
        }

        var attached = new List<EmberInstance>();
        foreach (var entity in new[] { World.GetEntity(World.Root) }.Concat(World.Descendants(World.Root)).OfType<Entity>())
        {
            foreach (var component in World.ComponentsOf(entity))
            {
                var program = programs.FirstOrDefault(p => p.Schema.Name == component.SchemaName && p.Schema.Major == component.Major);
                if (program is null)
                {
                    continue;
                }

                var instance = Attach(program, entity.Id, actor, component.Id);
                if (instance.IsError)
                {
                    return Result<IReadOnlyList<EmberInstance>>.Fail(instance.Error!);
                }

                attached.Add(instance.Value);
            }
        }

        return attached;
    }

    /// <summary>
    /// Raises a sibling component's event as <c>Knock.pressed(alice)</c> names it: the one component
    /// whose schema's short name is <c>Knock</c>, its event <c>pressed</c>, and each argument a fixture
    /// the caller makes a resident of the world. Returns the handlers queued, or a typed error when
    /// no component, or more than one, carries the name.
    /// </summary>
    public Result<int> Fire(string call, Func<string, Resident> fixture)
    {
        var match = Call().Match(call.Trim());
        if (!match.Success)
        {
            return Result<int>.Fail(new HearthError(ErrorCode.ValidationFailed, $"\"{call}\" does not name a component's event: write it as Knock.pressed(alice).", "fire")
                .WithDetail("expected", "Component.event(fixture, ...)").WithDetail("found", call));
        }

        var shortName = match.Groups["component"].Value;
        var eventName = match.Groups["event"].Value;
        var named = new[] { World.GetEntity(World.Root) }.Concat(World.Descendants(World.Root)).OfType<Entity>()
            .SelectMany(World.ComponentsOf)
            .Where(component => component.SchemaName[(component.SchemaName.LastIndexOf('.') + 1)..] == shortName)
            .ToArray();
        if (named.Length != 1)
        {
            return Result<int>.Fail(new HearthError(ErrorCode.NotFound, $"{named.Length} component(s) in this world are called {shortName}, and an event is fired on exactly one.", shortName)
                .WithDetail("found", named.Length.ToString()).WithDetail("expected", "1"));
        }

        var arguments = match.Groups["arguments"].Value;
        var slots = arguments.Length == 0
            ? []
            : arguments.Split(',').Select(name => Slot.Of(fixture(name.Trim()).Id.Id)).ToArray();
        return Raise(named[0].Id, eventName, slots);
    }

    [GeneratedRegex(@"^(?<component>[A-Z][A-Za-z0-9_]*)\.(?<event>[a-z][A-Za-z0-9_]*)\((?<arguments>[^()]*)\)$")]
    private static partial Regex Call();

    /// <summary>Attaches an Ember to an entity, adding its component with the declared defaults.</summary>
    public Result<EmberInstance> Attach(CompiledEmber program, ElementId entity, ResidentId actor) => Attach(program, entity, actor, null);

    /// <summary>
    /// Attaches an Ember to an entity. With no component named, one is added with the declared
    /// defaults. With one named, the Ember adopts it: a loaded world's component keeps the values it
    /// was saved with, and a field it lacks takes its default.
    /// </summary>
    public Result<EmberInstance> Attach(CompiledEmber program, ElementId entity, ResidentId actor, ElementId? component)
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
        if (program.Uses.Count > 0)
        {
            // The uses bind before the defaults run, so a default reads what is provided.
            _users++;
            instance.SettleContext();
        }

        foreach (var (name, value) in program.Constants)
        {
            instance.Frame.Variables[program.VariableOf(name).Index] = Slot.Of(value);
        }

        foreach (var initialiser in program.Initialisers)
        {
            // A default is evaluated once, when the Ember attaches. One that reads a context value nothing gives yet leaves it at zero: the use is a dormant dependency on record.
            if (initialiser.Reads.Any(read => read.Use is { } use && !instance.IsBound(use)))
            {
                continue;
            }

            var run = instance.Run(initialiser.Chunk, initialiser.Reads);
            if (run.IsError)
            {
                return Result<EmberInstance>.Fail(run.Error!);
            }

            instance.Frame.Variables[initialiser.Variable.Index] = run.Value;
        }

        if (component is { } existing)
        {
            var loaded = World.GetComponent(existing);
            if (loaded is null || loaded.Owner != entity || loaded.SchemaName != program.Schema.Name || loaded.Major != program.Schema.Major)
            {
                return Result<EmberInstance>.Fail(new HearthError(ErrorCode.ValidationFailed, $"{existing.ToShortString()} is not a {program.Schema.Name} component on {entity.ToShortString()}.", existing.ToShortString())
                    .WithDetail("expected", $"{program.Schema.Name} on {entity.ToShortString()}")
                    .WithDetail("found", loaded is null ? "nothing" : $"{loaded.SchemaName} on {loaded.Owner.ToShortString()}"));
            }

            foreach (var variable in program.Variables.Where(static v => v.Kind != ValueKind.Signal))
            {
                if (loaded.Fields.Get(variable.FieldId) is { } saved)
                {
                    instance.Frame.Variables[variable.Index] = Slot.Of(saved);
                }
            }

            instance.Component = existing;
        }
        else
        {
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
        }

        _instances.Add(instance);
        _programs[(program.Schema.Name, program.Schema.Major)] = program;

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

        if (instance.Program.Uses.Count > 0)
        {
            _users--;
        }

        _instances.Remove(instance);
    }

    /// <summary>
    /// Retires the Embers running on a component that is about to leave the world, as an instance's part does
    /// when its Prototype changes. Their nodes leave the graph before anything can evaluate them against it.
    /// </summary>
    public void Retire(ElementId component)
    {
        foreach (var instance in _instances.Where(instance => instance.Component == component).ToArray())
        {
            Detach(instance);
        }
    }

    /// <summary>
    /// Brings an Ember up on a component that is already on an entity, as a loaded world's components are
    /// adopted: the program that names its schema keeps the values the component carries. A schema no brought-up
    /// program names is left as it is, which is the ordinary case for an instance's materialised parts.
    /// </summary>
    public Result<EmberInstance> Adopt(ElementId entity, ElementId component)
    {
        if (World.GetComponent(component) is not { } loaded)
        {
            return Result<EmberInstance>.Fail(new HearthError(ErrorCode.NotFound, $"No component {component.ToShortString()} to adopt.", component.ToShortString()));
        }

        if (_instances.Any(instance => instance.Component == component))
        {
            return Result<EmberInstance>.Fail(new HearthError(ErrorCode.Conflict, $"An Ember already runs on {component.ToShortString()}.", component.ToShortString()));
        }

        return _programs.TryGetValue((loaded.SchemaName, loaded.Major), out var program)
            ? Attach(program, entity, ResidentId.System, component)
            : Result<EmberInstance>.Fail(new HearthError(ErrorCode.NotFound, $"No Ember brought up in this world compiles to {loaded.SchemaName}.", loaded.SchemaName));
    }

    private void NoteWorld(ChronicleEvent change)
    {
        if (change.Kind == OpKind.RemoveComponent)
        {
            _componentGone = true;
        }

        if (_users == 0 || _contextMoved)
        {
            return;
        }

        if (change.Kind is OpKind.AddEntity or OpKind.RemoveEntity
            || (change.Kind == OpKind.SetField && (change.FieldId == EntitySchema.ContextField || change.FieldId == EntitySchema.ContextClosedField)))
        {
            _contextMoved = true;
        }
    }

    /// <summary>
    /// Binds each context use to its provider again after the world changed in a way that could move
    /// it. The tick loop calls this after every intake, so binding settles in the tick a change lands;
    /// a change made outside the loop is settled by the next tick, or by calling this.
    /// </summary>
    public void SettleContext()
    {
        if (_componentGone)
        {
            // An Ember whose component is gone must not run again against an id nothing answers.
            _componentGone = false;
            foreach (var instance in _instances.Where(instance => World.GetComponent(instance.Component) is null).ToArray())
            {
                Detach(instance);
            }
        }

        if (!_contextMoved)
        {
            return;
        }

        _contextMoved = false;
        foreach (var instance in _instances)
        {
            instance.SettleContext();
        }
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
