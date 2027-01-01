using Hearth.Kernel.Native;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.variant: one named set of opinions over a Prototype's body, which an instance may choose.</summary>
[NativeComponent(VariantSchema.Name, Description = "One variant of a Prototype: a named set of opinions over its body, kept as core.override components on this entity, which hangs under the Prototype's root outside the body. An instance chooses one variant of a group, and its own overrides still win over the variant's.")]
public static partial class VariantSchema
{
    public const string Name = "core.variant";

    [NativeField(GroupField, "group", "string", Hint = "The set this variant is one of, as theme; an instance chooses one variant of each group the Prototype offers.")]
    public const int GroupField = 1;

    [NativeField(NameField, "name", "string", Hint = "What this variant is called within its group, as warm.")]
    public const int NameField = 2;
}
