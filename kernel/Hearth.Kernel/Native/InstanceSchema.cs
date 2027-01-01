using Hearth.Kernel.Native;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.instance: an entity whose children are a body materialised from a Prototype.</summary>
[NativeComponent(InstanceSchema.Name, Description = "An instance of a Prototype: an entity whose children are a body materialised from it and edited through overrides, each a core.override on this component's entity. A tracking instance follows the Prototype as it changes; a pinned one stays on the snapshot it keeps.")]
public static partial class InstanceSchema
{
    public const string Name = "core.instance";

    [NativeField(PrototypeField, "prototype", "ref(entity)", Replication = ReplicationPolicy.Lww, Hint = "The Prototype's entity.")]
    [NativeRelation(RelationKind.Link, Cardinality.One, OnTargetRemoved.Clear)]
    public const int PrototypeField = 1;

    [NativeField(TrackingField, "tracking", "bool", Default = "true", Hint = "True to follow the Prototype as it changes. False to stay on the snapshot.")]
    public const int TrackingField = 2;

    [NativeField(SnapshotField, "snapshot", "string", Default = "\"\"", Hint = "The body a pinned instance stays on, as text. Empty while tracking.")]
    public const int SnapshotField = 3;
}
