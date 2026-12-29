using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Chronicles;

/// <summary>What kind of change an event records.</summary>
public enum OpKind
{
    SetField,
    AddEntity,
    RemoveEntity,
    AddComponent,
    RemoveComponent,

    /// <summary>A chronicled note with no state change: a cap reached, a fuel exhaustion, a promotion.</summary>
    Notice,
}

/// <summary>
/// One mutation in a session: sequence number, tick, actor, layer, target, before and after.
/// The Keeper appends, participants subscribe, agents query "what changed since sequence N",
/// and state at N plus the events after it reproduces state at any later sequence.
/// </summary>
public sealed record ChronicleEvent
{
    /// <summary>Assigned by the chronicle on append. Sequence numbers start at one in a fresh session.</summary>
    public ulong Sequence { get; init; }

    public required ulong Tick { get; init; }

    public required ResidentId Actor { get; init; }

    public required LayerId Layer { get; init; }

    public required OpKind Kind { get; init; }

    /// <summary>The entity or component the change is about.</summary>
    public required ElementId Target { get; init; }

    public int FieldId { get; init; }

    public Value? Before { get; init; }

    public Value? After { get; init; }

    /// <summary>Every event of one atomic change set shares a batch id.</summary>
    public required Guid Batch { get; init; }

    public string? Note { get; init; }

    public override string ToString() =>
        $"#{Sequence} t{Tick} {Actor} {Kind} {Target.ToShortString()}{(FieldId == 0 ? string.Empty : $"/{FieldId}")} [{Layer}]{(Note is null ? string.Empty : $" {Note}")}";
}

/// <summary>
/// The append-only event log of a session. A log may start at an offset: a Keeper that took over
/// or a replay that continues a snapshot keeps the original numbers, so "since N" survives a handover.
/// </summary>
public sealed class Chronicle
{
    private readonly List<ChronicleEvent> _events = [];

    private ulong _next = 1;

    private ulong _first;

    /// <summary>Fires for every event, after it has a sequence number.</summary>
    public event Action<ChronicleEvent>? Appended;

    public ulong Length => (ulong)_events.Count;

    /// <summary>The sequence of the oldest retained event, or zero when the chronicle is empty.</summary>
    public ulong FirstSequence => _first;

    /// <summary>The sequence of the newest event, or zero when the chronicle is empty.</summary>
    public ulong LastSequence => _next - 1;

    public IReadOnlyList<ChronicleEvent> All => _events;

    /// <summary>
    /// Appends an event with the next sequence number. An event that already carries a sequence and
    /// arrives into an empty chronicle starts the log at that number, which is what replay and handover need.
    /// </summary>
    public ChronicleEvent Append(ChronicleEvent e)
    {
        ulong sequence;
        if (_events.Count == 0)
        {
            sequence = e.Sequence == 0 ? 1 : e.Sequence;
            _first = sequence;
        }
        else
        {
            sequence = e.Sequence == _next ? e.Sequence : _next;
        }

        var withSequence = e with { Sequence = sequence };
        _events.Add(withSequence);
        _next = sequence + 1;
        Appended?.Invoke(withSequence);
        return withSequence;
    }

    /// <summary>Events with a sequence greater than <paramref name="sequence"/>, in order. Events before <see cref="FirstSequence"/> are not retained.</summary>
    public IEnumerable<ChronicleEvent> Since(ulong sequence)
    {
        var start = IndexOf(sequence) + 1;
        for (var i = start; i < _events.Count; i++)
        {
            yield return _events[i];
        }
    }

    public IReadOnlyList<ChronicleEvent> Range(ulong after, ulong through)
    {
        var from = IndexOf(after) + 1;
        var to = IndexOf(through) + 1;
        return from >= to ? [] : _events.GetRange(from, to - from);
    }

    public Result<ChronicleEvent> At(ulong sequence)
    {
        if (_events.Count > 0 && sequence >= _first && sequence < _next)
        {
            return _events[(int)(sequence - _first)];
        }

        return Result<ChronicleEvent>.Fail(new HearthError(ErrorCode.Gone, $"Sequence {sequence} is not in the chronicle (retained {_first} to {LastSequence}).")
            .WithDetail("first", _first.ToString()).WithDetail("last", LastSequence.ToString()));
    }

    /// <summary>The index of the event with that sequence, or the index of the last retained event before it.</summary>
    private int IndexOf(ulong sequence)
    {
        if (_events.Count == 0 || sequence < _first)
        {
            return -1;
        }

        if (sequence >= _next)
        {
            return _events.Count - 1;
        }

        return (int)(sequence - _first);
    }
}
