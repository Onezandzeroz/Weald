using System.Numerics;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Values;
using Hearth.Presentation;

namespace Hearth.Kernel.Presentation;

/// <summary>
/// Projects a world into a render packet. This is the only place the kernel meets the contract:
/// entities with a mesh become draws, entities with a light become lights, and the transform is
/// the entity's world transform. Nothing about components, schemas or logic crosses.
/// </summary>
public static class PacketBuilder
{
    public const string MeshSchema = "core.mesh";

    public const string LightSchema = "core.light";

    public static RenderPacket Build(World world, ulong frame, WorldView? view = null, bool fullReload = false)
    {
        var draws = new List<Draw>();
        var lights = new List<Light>();
        var entities = view is null ? world.Descendants(world.Root) : view.VisibleDescendants(world.Root);
        foreach (var entity in entities.Where(static e => e.Active))
        {
            var transform = view is null ? world.WorldTransform(entity) : world.WorldTransform(entity, view);
            foreach (var component in view is null ? world.ComponentsOf(entity) : view.VisibleComponents(entity))
            {
                if (component.Dormant || !entity.Active)
                {
                    continue;
                }

                if (component.SchemaName == MeshSchema && component.Get<AssetValue>("mesh") is { } mesh && !mesh.Hash.IsEmpty)
                {
                    var material = component.Get<AssetValue>("material");
                    var flags = DrawFlags.None;
                    if (component.Get<BoolValue>("castsShadow")?.Item == true)
                    {
                        flags |= DrawFlags.CastsShadow;
                    }

                    if (component.Get<BoolValue>("transparent")?.Item == true)
                    {
                        flags |= DrawFlags.Transparent;
                    }

                    if (component.Get<BoolValue>("uiLayer")?.Item == true)
                    {
                        flags |= DrawFlags.UiLayer;
                    }

                    draws.Add(new Draw(ToUInt128(entity.Id), mesh.Hash.ToPresentationAddress(), material is { Hash.IsEmpty: false } ? material.Hash.ToPresentationAddress() : UInt128.Zero, transform.ToFloats(), flags));
                }
                else if (component.SchemaName == LightSchema)
                {
                    var kind = component.Get<EnumValue>("kind")?.Item switch
                    {
                        "directional" => LightKind.Directional,
                        "spot" => LightKind.Spot,
                        _ => LightKind.Point,
                    };
                    var color = component.Get<ColorValue>("color") ?? new ColorValue(1, 1, 1, 1);
                    var forward = transform.ApplyDirection(new Vec3(0, 0, -1));
                    var length = forward.Length;
                    var direction = length > 0 ? forward * (1 / length) : new Vec3(0, 0, -1);
                    lights.Add(new Light(ToUInt128(entity.Id), kind, Floats(transform.T), Floats(direction), [(float)color.R, (float)color.G, (float)color.B], (float)(component.Get<FloatValue>("range")?.Item ?? 10), (float)(component.Get<FloatValue>("angle")?.Item ?? 45)));
                }
            }
        }

        return new RenderPacket(RenderPacket.CurrentVersion, frame, world.Tick, 1, fullReload ? PacketFlags.FullReload : PacketFlags.None, draws, lights, [], [], []);
    }

    public static UInt128 ToUInt128(ElementId id) => new(id.Upper, id.Lower);

    public static ElementId ToElementId(UInt128 id) => new((ulong)(id >> 64), (ulong)id);

    private static float[] Floats(Vec3 v) => [(float)v.X, (float)v.Y, (float)v.Z];
}
