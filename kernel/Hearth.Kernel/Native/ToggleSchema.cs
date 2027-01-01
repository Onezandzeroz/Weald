using Hearth.Kernel.Values;
using Hearth.Kernel.Native;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.toggle: its description, fields and ports are the attributes, which the generator emits as the kernel compiles.</summary>
[NativeComponent(ToggleSchema.Name, Description = "A thing with two states. Implements core.IToggle, so a relation declared as ref(iface:core.IToggle) binds to it without naming it.", Implements = new[] { "core.IToggle" }, Affordances = new[] { "open" })]
public static partial class ToggleSchema
{
    public const string Name = "core.toggle";

    [NativeField(IsOnField, "isOn", "bool", Default = "false", Replication = ReplicationPolicy.Keeper)]
    public const int IsOnField = 1;

    [NativeAction(ToggleAction, "toggle")]
    public const int ToggleAction = 1;

    [NativeAction(SetAction, "set", "isOn: bool")]
    public const int SetAction = 2;

    [NativeEvent(ChangedEvent, "onChanged", "isOn: bool")]
    public const int ChangedEvent = 1;
}
