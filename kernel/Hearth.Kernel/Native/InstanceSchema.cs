using Hearth.Kernel.Native;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.instance: an entity whose children are a body materialised from a Prototype.</summary>
[NativeComponent(InstanceSchema.Name, Description = "An instance of a Prototype: an entity whose children are a body materialised from it and edited through overrides, each a core.override on this component's entity. A tracking instance follows the Prototype as it changes; a pinned one stays on the snapshot it keeps.")]
[NativeVersion(1, "…and, for each group of variants its Prototype offers, the variant it takes, where it chooses one.")]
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

    /// <summary>For each variant group, the variant this instance takes, by name. Since v1.1.</summary>
    [NativeField(ChoicesField, "choices", "map(string, string)", Default = "{}", Since = 1, Replication = ReplicationPolicy.Lww, Hint = "For each group of variants its Prototype offers, the variant this instance takes, by name. A group left out takes the Prototype's default.")]
    public const int ChoicesField = 4;
}
