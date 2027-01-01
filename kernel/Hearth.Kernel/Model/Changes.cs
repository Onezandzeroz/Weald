using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>One change a resident asks the world for. Every change goes through <c>World.Commit</c>; there is no other way in.</summary>
public abstract record Change
{
    /// <summary>A human-readable reason, kept in the chronicle beside the change.</summary>
    public string? Note { get; init; }
}

/// <summary>Writes a value into one field of an entity or component.</summary>
public sealed record SetField(ElementId Holder, int FieldId, Value Value) : Change;

/// <summary>Creates an entity under a parent. Unspecified fields take their schema defaults.</summary>
public sealed record AddEntity(ElementId Parent, IReadOnlyDictionary<int, Value>? Fields = null, ElementId? Id = null, string? Name = null) : Change;

/// <summary>Removes an entity, its components and its subtree. Relations with the error rule can refuse.</summary>
public sealed record RemoveEntity(ElementId Entity) : Change;

/// <summary>Attaches a component to an entity. A schema this build does not know makes the component dormant, with its bytes kept.</summary>
public sealed record AddComponent(ElementId Entity, string SchemaName, int Major, IReadOnlyDictionary<int, Value>? Fields = null, ElementId? Id = null) : Change;

/// <summary>Removes a component. Relations with the error rule can refuse.</summary>
public sealed record RemoveComponent(ElementId Component) : Change;

    /// <summary>
    /// Provides a context value on an entity for what hangs under it, or replaces the one under that
    /// name. Merges per name at the front door, so concurrent provides both land.
    /// </summary>
    public sealed record ProvideContext(ElementId Entity, string Name, Value Value) : Change;

    /// <summary>Withdraws a context value. A use that read it is missing from then on.</summary>
    public sealed record DropContext(ElementId Entity, string Name) : Change;

    /// <summary>Replaces the item at an index of a list or an array.</summary>
    public sealed record SetItemAt(ElementId Holder, int FieldId, int Index, Value Value) : Change;

    /// <summary>
    /// Adds an item to the end of a list. Concurrent writers both land, each after what the earlier
    /// one added, in the order they settle. An array takes none: it merges as a whole.
    /// </summary>
    public sealed record AppendItem(ElementId Holder, int FieldId, Value Value) : Change;

    /// <summary>Inserts an item into a list at an index, from zero to its count.</summary>
    public sealed record InsertItem(ElementId Holder, int FieldId, int Index, Value Value) : Change;

    /// <summary>Removes the item at an index of a list.</summary>
    public sealed record RemoveItemAt(ElementId Holder, int FieldId, int Index) : Change;

    /// <summary>Sets the value under a key of a dictionary or a bag. A key that is not there is added.</summary>
    public sealed record SetKey(ElementId Holder, int FieldId, string Key, Value Value) : Change;

    /// <summary>Removes the value under a key of a dictionary or a bag. A key that is already gone is no change, so two writers may remove one key.</summary>
    public sealed record RemoveKey(ElementId Holder, int FieldId, string Key) : Change;

/// <summary>Records a note in the chronicle without touching state.</summary>
public sealed record Notice(string Text) : Change;

/// <summary>An atomic set of changes: every change validates and passes its permission check, or none of them lands.</summary>
public sealed class ChangeSet
{
    private ChangeSet(Guid id, IReadOnlyList<Change> changes)
    {
        Id = id;
        Changes = changes;
    }

    public Guid Id { get; }

    public IReadOnlyList<Change> Changes { get; }

    public int Count => Changes.Count;

    public static ChangeSet Of(params Change[] changes) => new(Guid.NewGuid(), changes);

    public static ChangeSet Of(IEnumerable<Change> changes) => new(Guid.NewGuid(), changes.ToArray());
}

/// <summary>What the front door did with a change set.</summary>
public sealed record CommitReceipt(Guid Batch, ulong FirstSequence, ulong LastSequence, int Changes, IReadOnlyList<ElementId> CreatedEntities, IReadOnlyList<ElementId> CreatedComponents);

/// <summary>One edit, expressed as data in a layer. Removing an opinion is an undo. A draft is a list of opinions before it is a change.</summary>
public sealed record Opinion
{
    public required ulong Sequence { get; init; }

    public required ulong Tick { get; init; }

    public required ResidentId Author { get; init; }

    public required LayerId Layer { get; init; }

    public required OpKind Kind { get; init; }

    public required ElementId Target { get; init; }

    public int FieldId { get; init; }

    public Value? Before { get; init; }

    public Value? After { get; init; }

    public string? Note { get; init; }

    /// <summary>The path an editor or an agent shows for this opinion, such as <c>Lamp/core.toggle/isOn</c>.</summary>
    public string Describe(string targetName) => Kind switch
    {
        OpKind.SetField => $"{targetName}/{FieldId}: {Before?.ToJson() ?? "none"} -> {After?.ToJson() ?? "none"}",
        OpKind.AddEntity => $"add entity {targetName}",
        OpKind.RemoveEntity => $"remove entity {targetName}",
        OpKind.AddComponent => $"add component {targetName}",
        OpKind.RemoveComponent => $"remove component {targetName}",
        _ => Note ?? Kind.ToString(),
    };
}

/// <summary>A named set of opinions. The base holds the saved world, the session holds shared live edits, a draft belongs to one resident.</summary>
public sealed class Layer
{
    private readonly List<Opinion> _opinions = [];

    public Layer(LayerId id, ResidentId owner)
    {
        Id = id;
        Owner = owner;
    }

    public LayerId Id { get; }

    public ResidentId Owner { get; }

    public IReadOnlyList<Opinion> Opinions => _opinions;

    public int Count => _opinions.Count;

    internal void Add(Opinion opinion) => _opinions.Add(opinion);

    internal bool Remove(ulong sequence)
    {
        var removed = _opinions.RemoveAll(o => o.Sequence == sequence);
        return removed > 0;
    }

    internal void Clear() => _opinions.Clear();
}

/// <summary>The outcome of moving a draft into the session layer: what landed and what did not, each with a reason.</summary>
public sealed record PromotionReport(int Promoted, IReadOnlyList<string> Accepted, IReadOnlyList<Conflict> Conflicts);

/// <summary>A competing edit found during promotion. Nothing drops silently: the loser is listed.</summary>
public sealed record Conflict(ElementId Target, int FieldId, string Reason, ResidentId Other, ulong OtherSequence);
