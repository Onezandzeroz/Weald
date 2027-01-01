using Hearth.Kernel.Native;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.override: one edit an instance makes to its Prototype's body, by path.</summary>
[NativeComponent(OverrideSchema.Name, Description = "One edit an instance makes to its Prototype's body: fields set on one element, a removal, a move or an addition, by path. An override is a component like any other, so it is chronicled, replicated, inspected and undone like any other, and the instance's component list is the order they apply in.")]
public static partial class OverrideSchema
{
    public const string Name = "core.override";

    public const string Set = "set";

    public const string Remove = "remove";

    public const string Move = "move";

    public const string Add = "add";

    [NativeField(OpField, "op", "enum(core.overrideOp)", Default = "\"set\"", Hint = "set, remove, move or add.")]
    public const int OpField = 1;

    [NativeField(PathField, "path", "string", Hint = "The element of the body the edit is about, as Frame/Shelf. A name shared by siblings is told apart as Shelf#1a2b3c, with six characters of its source. The body's root is the empty path.")]
    public const int PathField = 2;

    [NativeField(FieldsField, "fields", "map(string, raw)", Default = "{}", Hint = "What a set writes on that element: each field by name with its tagged value. An entity's field is named as it is; a component's by its schema's short name and the field, as toggle.isOn.")]
    public const int FieldsField = 3;

    [NativeField(ParentField, "parent", "string", Default = "\"\"", Hint = "For a move, the path of the new parent; for an add, the socket or path it is added under.")]
    public const int ParentField = 4;

    [NativeField(IndexField, "index", "int", Default = "-1", Hint = "Where among the parent's children. Negative is the end.")]
    public const int IndexField = 5;

    [NativeField(PrototypeField, "prototype", "ref(entity)", Hint = "For an add, the Prototype placed there.")]
    [NativeRelation(RelationKind.Link, Cardinality.One, OnTargetRemoved.Clear)]
    public const int PrototypeField = 6;
}
