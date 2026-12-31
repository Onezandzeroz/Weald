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
/// nodes it put in the reactive graph. The same compiled Ember serves every instance of it.
/// </summary>
public sealed class EmberInstance
{
    private readonly EmberRuntime _runtime;

    private readonly List<SignalNode> _nodes = [];

    private readonly Dictionary<string, SignalNode> _signals = new(StringComparer.Ordinal);

    private readonly List<HearthError> _dormant = [];

    private readonly List<DelayNode> _delays = [];

    private ulong _fuelTick = ulong.MaxValue;

    internal EmberInstance(CompiledEmber program, ElementId entity, EmberRuntime runtime)
    {
        Program = program;
        Entity = entity;
        _runtime = runtime;
        Site = new EmberSite(runtime.World, entity);
        Frame = new Frame { Variables = new Slot[program.Variables.Count], Nodes = new Slot[program.Delays.Count] };
    }

    public CompiledEmber Program { get; }

    public ElementId Entity { get; }

    /// <summary>The component this Ember is on the entity. Set when the attach lands.</summary>
    public ElementId Component { get; internal set; }

    public EmberSite Site { get; }

    public Frame Frame { get; }

    /// <summary>What this Ember has left to spend in the current tick, across all of its nodes.</summary>
    public int FuelLeft => Fuel.Remaining;

    /// <summary>One tick of virtual time, in seconds.</summary>
    internal double TickSeconds => _runtime.TickSeconds;

    internal Fuel Fuel;

    internal bool Live { get; private set; }

    public IReadOnlyList<SignalNode> Nodes => _nodes;

    /// <summary>The signal node with an Ember's name, or null when the Ember declares none by that name.</summary>
    public SignalNode? Signal(string name) => _signals.GetValueOrDefault(name);

    /// <summary>Reads and drives that found nothing to attach to yet. Each is a typed error, also in the chronicle as a notice.</summary>
    public IReadOnlyList<HearthError> Dormant => _dormant;

    internal void GoLive() => Live = true;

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
    internal Result<Slot> Run(Chunk chunk, IReadOnlyList<Read> reads) => Run(chunk, reads, null, null);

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

    internal SignalNode? NodeOf(Read read) => read.Delay is { } delay ? _delays[delay.Index] : read.Variable is { Kind: ValueKind.Signal } signal ? _signals[signal.Name] : null;

    private void Refresh(IReadOnlyList<Read> reads)
    {
        Frame.Tick = _runtime.World.Tick;
        Frame.Now = _runtime.Loop.VirtualSeconds;
        if (_fuelTick != Frame.Tick)
        {
            Fuel = new Fuel(EmberRuntime.DefaultFuel);
            _fuelTick = Frame.Tick;
        }

        if (!Live)
        {
            return;
        }

        // Signals and delay nodes write their outputs into the frame themselves; only fields are read from the world.
        var component = _runtime.World.GetComponent(Component);
        foreach (var read in reads)
        {
            if (read.Delay is not null || read.Variable is not { } field || field.Kind == ValueKind.Signal)
            {
                continue;
            }

            var value = component?.Fields.Get(field.FieldId);
            Frame.Variables[field.Index] = value is null ? Slot.None : Slot.Of(value);
        }
    }

    /// <summary>Builds the Ember's nodes, wires their dependencies and puts them in the graph.</summary>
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
    }

    /// <summary>The error the graph found in this Ember's wiring, such as a cycle the compiler did not see.</summary>
    public HearthError? WiringError => _ordered.IsError ? _ordered.Error : null;

    private Result _ordered = Result.Ok();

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
/// Attaches compiled Embers to entities and keeps the graph they run in. Every write an Ember makes
/// goes through the tick loop's front door, so the chronicle sees it and permissions apply to it.
/// </summary>
public sealed class EmberRuntime
{
    public const int DefaultFuel = 10_000;

    private readonly TickLoop _loop;

    private readonly Machine _vm = new();

    private readonly List<EmberInstance> _instances = [];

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

    /// <summary>
    /// Attaches an Ember to an entity as a component: registers its schema if the build has not seen
    /// it, evaluates its defaults, adds the component through the front door, and builds its nodes.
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

        var instance = new EmberInstance(program, entity, this);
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
        instance.GoLive();
        instance.Build();
        _instances.Add(instance);
        return instance;
    }

    /// <summary>Removes an Ember's nodes from the graph. Its component stays until something removes it.</summary>
    public void Detach(EmberInstance instance)
    {
        foreach (var node in instance.Nodes)
        {
            Graph.Remove(node);
        }

        _instances.Remove(instance);
    }
}
