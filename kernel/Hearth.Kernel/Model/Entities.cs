using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// The values of one element, keyed by field id and kept sorted by it, so iteration is already in
/// canonical order. Fields a build has no schema for are kept as raw text and written back untouched.
/// </summary>
public sealed class FieldSet
{
    private readonly SortedDictionary<int, Value> _values;

    public FieldSet()
    {
        _values = new SortedDictionary<int, Value>();
    }

    public FieldSet(IEnumerable<KeyValuePair<int, Value>> initial)
    {
        _values = new SortedDictionary<int, Value>();
        foreach (var (id, value) in initial)
        {
            _values[id] = value;
        }
    }

    public IReadOnlyDictionary<int, Value> Values => _values;

    public int Count => _values.Count;

    public Value? Get(int fieldId) => _values.GetValueOrDefault(fieldId);

    public T? Get<T>(int fieldId)
        where T : Value => _values.GetValueOrDefault(fieldId) as T;

    public Result<Value> GetRequired(int fieldId, string path) =>
        _values.TryGetValue(fieldId, out var value) ? value : new HearthError(ErrorCode.NotFound, $"Field {fieldId} has no value.", path);

    /// <summary>The element whose fields these are, and who is told when they change. The world sets both when it takes a field set in.</summary>
    internal ElementId Owner { get; set; }

    internal Action<ElementId, int>? Changed { get; set; }

    internal void Set(int fieldId, Value value)
    {
        _values[fieldId] = value;
        Changed?.Invoke(Owner, fieldId);
    }

    internal bool Remove(int fieldId)
    {
        var removed = _values.Remove(fieldId);
        if (removed)
        {
            Changed?.Invoke(Owner, fieldId);
        }

        return removed;
    }

    public FieldSet Clone() => new(_values);

    public override string ToString() => string.Join(", ", _values.Select(pair => $"{pair.Key}={pair.Value.ToJson()}"));
}

/// <summary>
/// A node in the world tree. Its own fields follow the built-in <c>core.entity</c> schema, so the
/// tree's structure is ordinary data: validated, chronicled and version-tolerant like everything else.
/// </summary>
public sealed class Entity
{
    public required ElementId Id { get; init; }

    public required FieldSet Fields { get; init; }

    public ElementId Parent => Fields.Get<RefValue>(EntitySchema.ParentField)?.Target ?? ElementId.Empty;

    public IReadOnlyList<ElementId> Children => RefList(EntitySchema.ChildrenField);

    public IReadOnlyList<ElementId> Components => RefList(EntitySchema.ComponentsField);

    public string Name => Fields.Get<StringValue>(EntitySchema.NameField)?.Item ?? string.Empty;

    public bool Active => Fields.Get<BoolValue>(EntitySchema.ActiveField)?.Item ?? true;

    public VectorValue? Position => Fields.Get<VectorValue>(EntitySchema.PositionField);

    public QuaternionValue? Rotation => Fields.Get<QuaternionValue>(EntitySchema.RotationField);

    public VectorValue? Scale => Fields.Get<VectorValue>(EntitySchema.ScaleField);

    public IReadOnlyList<string> Tags => Fields.Get<ListValue>(EntitySchema.TagsField)?.Items.OfType<StringValue>().Select(static s => s.Item).ToArray() ?? [];

    /// <summary>The instance this element was materialised for, or empty when it is no instance's.</summary>
    public ElementId InstanceOf => Fields.Get<RefValue>(EntitySchema.InstanceOfField) is { IsNone: false } from ? from.Target : ElementId.Empty;

    /// <summary>This element's path in its instance's body, or empty when it is no instance's.</summary>
    public string BodyPath => Fields.Get<StringValue>(EntitySchema.BodyPathField)?.Item ?? string.Empty;

    /// <summary>True for an element a Prototype's body was materialised into: a resident's edit here is an override on its instance.</summary>
    public bool IsMaterialised => !InstanceOf.IsEmpty;

    private IReadOnlyList<ElementId> RefList(int fieldId) =>
        Fields.Get<ListValue>(fieldId)?.Items.OfType<RefValue>().Select(static r => r.Target).ToArray() ?? [];

    public override string ToString() => string.IsNullOrEmpty(Name) ? $"entity {Id.ToShortString()}" : $"entity \"{Name}\" {Id.ToShortString()}";
}

/// <summary>An instance of a schema attached to an entity. A component whose schema this build does not know is dormant and takes no part in simulation.</summary>
public sealed class Component
{
    public required ElementId Id { get; init; }

    public required ElementId Owner { get; init; }

    public required string SchemaName { get; init; }

    public required int Major { get; init; }

    /// <summary>The minor version the writer knew. A build with a later minor reads the component with its own.</summary>
    public int Minor { get; init; }

    public required FieldSet Fields { get; init; }

    /// <summary>The schema this build reads the component with, or null when the component is dormant.</summary>
    public Schema? Schema { get; internal set; }

    public bool Dormant => Schema is null;

    public T? Get<T>(int fieldId)
        where T : Value => Fields.Get<T>(fieldId);

    public T? Get<T>(string fieldName)
        where T : Value => Schema?.Field(fieldName) is { } field ? Fields.Get<T>(field.Id) : null;

    public override string ToString() => $"{SchemaName} v{Major}.{Minor} {Id.ToShortString()}{(Dormant ? " (dormant)" : string.Empty)}";
}
