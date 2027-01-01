using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// One edit an instance makes to its Prototype's body, read from its <c>core.override</c> component. A path names
/// the element, a key names a field: the entity's own by name, a component's as <c>Toggle.isOn</c>.
/// </summary>
public sealed record Override(ElementId Id, string Op, string Path, MapValue Fields, string Parent, int Index, ElementId Prototype)
{
    public static Override Read(Component component) => new(
        component.Id,
        component.Get<EnumValue>(OverrideSchema.OpField)?.Item ?? OverrideSchema.Set,
        component.Get<StringValue>(OverrideSchema.PathField)?.Item ?? string.Empty,
        component.Get<MapValue>(OverrideSchema.FieldsField) ?? MapValue.Empty,
        component.Get<StringValue>(OverrideSchema.ParentField)?.Item ?? string.Empty,
        (int)(component.Get<IntValue>(OverrideSchema.IndexField)?.Item ?? -1),
        component.Get<RefValue>(OverrideSchema.PrototypeField) is { IsNone: false } prototype ? prototype.Target : ElementId.Empty);

    /// <summary>The key an override uses for a component's field: the schema's short name and the field, as <c>Toggle.isOn</c>.</summary>
    public static string Key(string schemaName, string field) => Short(schemaName) + "." + field;

    /// <summary>A schema's short name, as <c>Toggle</c> for <c>core.toggle</c>.</summary>
    public static string Short(string schemaName) => schemaName[(schemaName.LastIndexOf('.') + 1)..];

    /// <summary>The value an override keeps, in its tagged form.</summary>
    public static RawValue Tagged(Value value) => new(value.ToJson());

    /// <summary>The value an override kept as text, read back in its own type.</summary>
    public static Result<Value> Untag(Value tagged) => tagged is RawValue raw ? ValueJson.Parse(raw.Json, null) : tagged;

    /// <summary>Sets fields on the element at a path.</summary>
    public static Override Setting(string path, MapValue fields) => new(ElementId.Empty, OverrideSchema.Set, path, fields, string.Empty, -1, ElementId.Empty);

    /// <summary>Removes the element at a path.</summary>
    public static Override Removing(string path) => new(ElementId.Empty, OverrideSchema.Remove, path, MapValue.Empty, string.Empty, -1, ElementId.Empty);

    /// <summary>Moves the element at a path under another, at an index; a negative index is the end.</summary>
    public static Override Moving(string path, string parent, int index) => new(ElementId.Empty, OverrideSchema.Move, path, MapValue.Empty, parent, index, ElementId.Empty);

    /// <summary>Places an instance of a Prototype under a socket or a path, at an index.</summary>
    public static Override Adding(string parent, int index, ElementId prototype) => new(ElementId.Empty, OverrideSchema.Add, string.Empty, MapValue.Empty, parent, index, prototype);

    /// <summary>The fields of the <c>core.override</c> component that records this edit.</summary>
    public Dictionary<int, Value> ToFields() => new()
    {
        [OverrideSchema.OpField] = new EnumValue(Op),
        [OverrideSchema.PathField] = new StringValue(Path),
        [OverrideSchema.FieldsField] = Fields,
        [OverrideSchema.ParentField] = new StringValue(Parent),
        [OverrideSchema.IndexField] = new IntValue(Index),
        [OverrideSchema.PrototypeField] = Prototype.IsEmpty ? RefValue.None : new RefValue(Prototype),
    };
}
