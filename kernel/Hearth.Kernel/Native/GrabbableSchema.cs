using Hearth.Kernel.Values;
using Hearth.Kernel.Native;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.grabbable: its description, fields and ports are the attributes, which the generator emits as the kernel compiles.</summary>
[NativeComponent(GrabbableSchema.Name, Description = "Lets hands and agents pick the entity up. A hand closing in VR and an agent calling grab both produce an intent the Keeper decides; grabbing transfers the ownership lease and releasing ends it.", Implements = new[] { "core.IGrabbable" }, Affordances = new[] { "grasp" })]
public static partial class GrabbableSchema
{
    public const string Name = "core.grabbable";

    [NativeField(HoldPoseField, "holdPose", "string", Default = "\"default\"", Hint = "The named grip in the rig's pose set.")]
    public const int HoldPoseField = 1;

    [NativeField(HeldByField, "heldBy", "ref(entity)", Replication = ReplicationPolicy.Keeper, Hint = "The holder, or none. The lease follows this field.")]
    [NativeRelation(RelationKind.Owner, Cardinality.One, OnTargetRemoved.Clear)]
    public const int HeldByField = 2;

    [NativeEvent(GrabbedEvent, "onGrabbed", "who: ref(entity)")]
    public const int GrabbedEvent = 1;

    [NativeEvent(ReleasedEvent, "onReleased")]
    public const int ReleasedEvent = 2;
}
