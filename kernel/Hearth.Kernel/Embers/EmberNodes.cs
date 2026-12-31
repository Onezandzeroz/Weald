using Hearth.Kernel.Errors;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;

namespace Hearth.Kernel.Embers;

/// <summary>
/// A node of an attached Ember. It runs chunks against the Ember's frame, and <see cref="Wire"/> connects
/// what it reads once every node exists: a field read marks it dirty when the field changes, a signal
/// read makes it depend on that signal, and a sampled read connects nothing.
/// </summary>
internal abstract class EmberNode(string name, EmberInstance ember, IReadOnlyList<Read> inputs) : SignalNode(name)
{
    protected EmberInstance Ember { get; } = ember;

    /// <summary>What the node's chunks read.</summary>
    internal IReadOnlyList<Read> Inputs { get; } = inputs;

    /// <summary>True once the node holds a value: it has evaluated without failing. A node whose input has none does not run.</summary>
    internal abstract bool HasValue { get; }

    protected Result<Slot> Run(Chunk chunk)
    {
        var run = Ember.Run(chunk, Inputs);
        if (run.IsError)
        {
            Ember.Fail(run.Error!);
        }

        return run;
    }

    internal virtual void Wire()
    {
        foreach (var read in Inputs)
        {
            if (read.Sampled)
            {
                continue;
            }

            if (read.Delay is not null || read.Variable is { Kind: ValueKind.Signal })
            {
                DependsOn(Ember.NodeOf(read)!);
            }
            else if (read.Variable is { } field)
            {
                Reads(Ember.Component, field.FieldId);
            }
        }
    }

}

/// <summary>
/// A signal, an output or a drive: one chunk whose result is kept as the node's value and handed to
/// its sink when it changes. A value that did not change wakes nothing downstream.
/// </summary>
internal sealed class ProgramNode : EmberNode
{
    private readonly Chunk _chunk;

    private readonly Action<EmberInstance, Slot> _sink;

    private Slot _last;

    private bool _has;

    public ProgramNode(string name, Chunk chunk, IReadOnlyList<Read> inputs, EmberInstance ember, Action<EmberInstance, Slot> sink)
        : base(name, ember, inputs)
    {
        _chunk = chunk;
        _sink = sink;
    }

    public Slot Output => _last;

    internal override bool HasValue => _has;

    protected override void Evaluate()
    {
        var run = Run(_chunk);
        if (run.IsError)
        {
            HearthException.Throw(run.Error!);
        }

        var changed = !_has || !_last.SameAs(run.Value);
        _last = run.Value;
        _has = true;
        Changed = changed;
        if (changed)
        {
            _sink(Ember, run.Value);
        }
    }
}

/// <summary>
/// A delay primitive. Its reads of signals are delay edges, which is what breaks a cycle, and it also
/// reads itself as of the previous tick, which is what moves <c>smooth</c> a step per tick and shifts
/// <c>previous</c> once more after an input changes. Its output sits in the Ember's frame.
/// </summary>
internal sealed class DelayNode : EmberNode
{
    private readonly CompiledDelay _delay;

    private readonly SlotKind _kind;

    private Slot _last;

    private bool _started;

    private bool _has;

    private double _value;

    private double _from;

    private double _target;

    private double _duration;

    private double _elapsed;

    private bool _moving;

    private Slot[] _buffer = [];

    private int _head;

    /// <summary>The value each field read delivered last tick.</summary>
    private readonly Dictionary<int, Slot> _previous = [];

    /// <summary>Set when a field the node read has moved on since the value it delivered this tick.</summary>
    internal bool InputMoved { get; set; }

    /// <summary>The tick in which fields were last handed to this node as of the tick before. They are handed over once a tick, however many chunks it runs.</summary>
    internal ulong HandedTick { get; set; } = ulong.MaxValue;

    /// <summary>True once the node has run. Its first output may be nothing, which reads as zero: the input it delays on had no value a tick ago.</summary>
    internal override bool HasValue => _started;

    public DelayNode(CompiledDelay delay, EmberInstance ember) : base($"{ember.Program.Source.Name}.{delay.Spec.Name}", ember, delay.Reads)
    {
        _delay = delay;
        _kind = Slot.KindOf(delay.Spec.Type.Kind);
    }

    internal override void Wire()
    {
        foreach (var read in Inputs)
        {
            if (read.Sampled)
            {
                continue;
            }

            if (read.Delay is not null || read.Variable is { Kind: ValueKind.Signal })
            {
                DelayedBy(Ember.NodeOf(read)!);
            }
            else if (read.Variable is { } field)
            {
                Reads(Ember.Component, field.FieldId);
            }
        }

        DelayedBy(this);
    }

    private Slot Read(int argument)
    {
        var run = Ember.Run(_delay.Arguments[argument], Inputs, _delay.Spec.Kind == DelayKind.Smooth ? null : this, _previous);
        if (run.IsError)
        {
            Ember.Fail(run.Error!);
            HearthException.Throw(run.Error!);
        }

        return run.Value;
    }

    private static double Number(Slot slot) => slot.Kind == SlotKind.Int ? slot.I : slot.F;

    /// <summary>Holds the node's output. The node stays awake for another tick when its value moved or a field it read did.</summary>
    private void Put(Slot value, bool moved = false)
    {
        Changed = !_has || !_last.SameAs(value) || moved;
        _last = value;
        _has = true;
        Ember.Frame.Nodes[_delay.Spec.Index] = value;
    }

    protected override void Evaluate()
    {
        switch (_delay.Spec.Kind)
        {
            case DelayKind.Smooth:
                Smooth();
                break;
            case DelayKind.Previous:
                Previous();
                break;
            default:
                Delayed();
                break;
        }
    }

    /// <summary>
    /// Follows its input with a cubic ease: a new target starts a move from the present value that
    /// lasts the given time, and a change on the way restarts the move from where it is. A move of no
    /// length is a jump.
    /// </summary>
    private void Smooth()
    {
        var target = Number(Read(0));
        var over = Read(1).F;
        if (!_started)
        {
            _started = true;
            _value = _target = target;
            Put(Slot.Number(_kind, _value));
            return;
        }

        if (target != _target)
        {
            _target = target;
            _from = _value;
            _elapsed = 0;
            _duration = Math.Max(over, 0);
            _moving = _duration > 0;
            if (!_moving)
            {
                _value = target;
            }
        }

        if (_moving)
        {
            _elapsed += Ember.TickSeconds;
            var u = Math.Min(_elapsed / _duration, 1);
            _value = _from + (_target - _from) * (u * u * (3 - 2 * u));
            if (u >= 1)
            {
                _value = _target;
                _moving = false;
            }
        }

        Put(Slot.Number(_kind, _value));
    }

    /// <summary>The input as it stood at the end of the previous tick; the input itself on the first tick.</summary>
    private void Previous()
    {
        _started = true;
        InputMoved = false;
        var held = Read(0);
        Put(held, InputMoved);
    }

    /// <summary>The input as it was the given number of ticks ago, to the nearest tick.</summary>
    private void Delayed()
    {
        InputMoved = false;
        var value = Read(0);
        var ticks = Math.Max(0, (int)Math.Round(Read(1).F / Ember.TickSeconds));
        if (!_started || ticks + 1 != _buffer.Length)
        {
            // A new depth starts from what is held now: nothing older exists yet.
            var fill = _started ? _last : value;
            _buffer = new Slot[ticks + 1];
            Array.Fill(_buffer, fill);
            _head = 0;
            _started = true;
        }

        _buffer[_head] = value;
        _head = (_head + 1) % _buffer.Length;
        // The ring keeps draining while its newest value has yet to reach its oldest.
        Put(_buffer[_head], InputMoved || !_buffer[_head].SameAs(value));
    }
}
