using Hearth.Kernel.Values;
using Hearth.Kernel.Native;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.light: its description, fields and ports are the attributes, which the generator emits as the kernel compiles.</summary>
[NativeComponent(LightSchema.Name, Description = "A light in the scene. Directional lights use direction, point lights use range, spot lights use both range and angle.")]
public static partial class LightSchema
{
    public const string Name = "core.light";

    [NativeField(KindField, "kind", "enum(core.lightKind)", Default = "\"point\"", Hint = "directional, point or spot.")]
    public const int KindField = 1;

    [NativeField(ColorField, "color", "color", Default = "[1, 1, 1, 1]")]
    public const int ColorField = 2;

    [NativeField(IntensityField, "intensity", "float", Default = "1", Unit = "candela")]
    public const int IntensityField = 3;

    [NativeField(RangeField, "range", "float", Default = "10", Unit = "metre")]
    public const int RangeField = 4;

    [NativeField(AngleField, "angle", "float", Default = "45", Unit = "degree", Hint = "Half-angle of the cone. Spot lights only.")]
    public const int AngleField = 5;
}
