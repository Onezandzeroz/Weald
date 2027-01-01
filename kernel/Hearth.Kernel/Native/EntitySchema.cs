using System.Text.RegularExpressions;
using Hearth.Kernel.Native;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>
/// The built-in schema of every entity. An entity's own fields are a component like any other, so
/// validation, version tolerance and unknown-field preservation apply to the tree itself. The class
/// is the schema's one definition: the generator reads the attributes as the kernel compiles and
/// emits the schema the registry starts from, and each field's name beside its id.
/// </summary>
[NativeComponent(EntitySchema.Name, Major = Major)]
[NativeVersion(0, "The built-in fields of every entity: its place in the tree, its local transform, its name and tags. An entity's own fields are a component like any other, so validation, version tolerance and unknown-field preservation apply to the tree itself.")]
[NativeVersion(1, "The built-in fields of every entity: its place in the tree, its local transform, its name and tags, and the context values it provides to what hangs under it. An entity's own fields are a component like any other, so validation, version tolerance and unknown-field preservation apply to the tree itself.")]
[NativeVersion(2, "The built-in fields of every entity: its place in the tree, its local transform, its name and tags, the context values it provides to what hangs under it, and, for an element materialised from a Prototype, the instance it belongs to and its path in that instance's body. An entity's own fields are a component like any other, so validation, version tolerance and unknown-field preservation apply to the tree itself.")]
public static partial class EntitySchema
{
    public const string Name = "core.entity";

    public const int Major = 1;

    [NativeField(ParentField, "parent", "ref(entity)", Replication = ReplicationPolicy.Lww, Hint = "The entity this one hangs under. None on the root. Removing a parent removes its children.")]
    [NativeRelation(RelationKind.Owner, Cardinality.One, OnTargetRemoved.Cascade)]
    public const int ParentField = 1;

    [NativeField(ChildrenField, "children", "list(ref(entity))", Replication = ReplicationPolicy.Lww, Hint = "Child entities in display order. Removing a child drops it from this list.")]
    [NativeRelation(RelationKind.Child, Cardinality.Ordered, OnTargetRemoved.Clear)]
    public const int ChildrenField = 2;

    [NativeField(ComponentsField, "components", "list(ref(component))", Replication = ReplicationPolicy.Lww, Hint = "Components in attachment order.")]
    [NativeRelation(RelationKind.Component, Cardinality.Ordered, OnTargetRemoved.Clear)]
    public const int ComponentsField = 3;

    [NativeField(NameField, "name", "string", Default = "\"\"", Hint = "A label inside the parent's scope. Names never carry identity; ids do.")]
    public const int NameField = 4;

    [NativeField(ActiveField, "active", "bool", Default = "true", Hint = "An inactive entity and its subtree take no part in simulation or drawing.")]
    public const int ActiveField = 5;

    [NativeField(PositionField, "position", "vector", Default = "[0, 0, 0]", Replication = ReplicationPolicy.Lww, Unit = "metre", Hint = "Local position relative to the parent.")]
    public const int PositionField = 6;

    [NativeField(RotationField, "rotation", "quaternion", Default = "[0, 0, 0, 1]", Replication = ReplicationPolicy.Lww, Hint = "Local rotation as x, y, z, w.")]
    public const int RotationField = 7;

    [NativeField(ScaleField, "scale", "vector", Default = "[1, 1, 1]", Replication = ReplicationPolicy.Lww, Hint = "Local scale per axis.")]
    public const int ScaleField = 8;

    [NativeField(TagsField, "tags", "list(string)", Default = "[]", Hint = "Free labels for finding and filtering.")]
    public const int TagsField = 9;

    /// <summary>The context values an entity provides to what hangs under it, by dotted name, each in its tagged form. Since v1.1.</summary>
    [NativeField(ContextField, "context", "map(string, raw)", Default = "{}", Replication = ReplicationPolicy.Lww, Since = 1, Hint = "The context values this entity provides to what hangs under it, by dotted name. Each value is kept in its tagged form, so its type travels with it. Written one name at a time through the front door, so two provides in one tick both land.")]
    public const int ContextField = 10;

    /// <summary>True when what hangs under the entity inherits no context from above it. Since v1.1.</summary>
    [NativeField(ContextClosedField, "contextClosed", "bool", Default = "false", Since = 1, Hint = "True when what hangs under this entity inherits nothing from above it: a use under a closed scope resolves on this entity or below it, or is missing.")]
    public const int ContextClosedField = 11;

    /// <summary>For an element materialised from a Prototype, its path in the instance's body. Since v1.2.</summary>
    [NativeField(BodyPathField, "bodyPath", "string", Default = "\"\"", Since = 2, Hint = "For an element materialised from a Prototype, its path in the instance's body. Empty on anything else.")]
    public const int BodyPathField = 12;

    /// <summary>For an element materialised from a Prototype, the instance it belongs to, which removes it when the instance goes. Since v1.2.</summary>
    [NativeField(InstanceOfField, "instanceOf", "ref(entity)", Since = 2, Hint = "For an element materialised from a Prototype, the instance it belongs to. None on anything else.")]
    [NativeRelation(RelationKind.Link, Cardinality.One, OnTargetRemoved.Cascade)]
    public const int InstanceOfField = 13;

    /// <summary>A context name: dotted lowerCamel segments, such as <c>outfit.accent</c> or <c>world.rules.maxSpeed</c>.</summary>
    public static readonly Regex ContextNamePattern = new(@"^[a-z][A-Za-z0-9_]*(\.[a-z][A-Za-z0-9_]*)*$", RegexOptions.Compiled);

    public static readonly Regex EntityNamePattern = new(@"^[a-z][a-zA-Z0-9]*$|^[A-Z][a-zA-Z0-9]*( [A-Z][a-zA-Z0-9]*)*$", RegexOptions.Compiled);

    public static VectorValue DefaultPosition { get; } = new(0, 0, 0);

    public static QuaternionValue DefaultRotation { get; } = QuaternionValue.Identity;

    public static VectorValue DefaultScale { get; } = new(1, 1, 1);
}
