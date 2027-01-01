using System.Numerics;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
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

                if (component.SchemaName == MeshSchema.Name && component.Get<AssetValue>(MeshSchema.MeshName) is { } mesh && !mesh.Hash.IsEmpty)
                {
                    var material = component.Get<AssetValue>(MeshSchema.MaterialName);
                    var flags = DrawFlags.None;
                    if (component.Get<BoolValue>(MeshSchema.CastsShadowName)?.Item == true)
                    {
                        flags |= DrawFlags.CastsShadow;
                    }

                    if (component.Get<BoolValue>(MeshSchema.TransparentName)?.Item == true)
                    {
                        flags |= DrawFlags.Transparent;
                    }

                    if (component.Get<BoolValue>(MeshSchema.UiLayerName)?.Item == true)
                    {
                        flags |= DrawFlags.UiLayer;
                    }

                    draws.Add(new Draw(ToUInt128(entity.Id), mesh.Hash.ToPresentationAddress(), material is { Hash.IsEmpty: false } ? material.Hash.ToPresentationAddress() : UInt128.Zero, transform.ToFloats(), flags));
                }
                else if (component.SchemaName == LightSchema.Name)
                {
                    var kind = component.Get<EnumValue>(LightSchema.KindName)?.Item switch
                    {
                        "directional" => LightKind.Directional,
                        "spot" => LightKind.Spot,
                        _ => LightKind.Point,
                    };
                    var color = component.Get<ColorValue>(LightSchema.ColorName) ?? new ColorValue(1, 1, 1, 1);
                    var forward = transform.ApplyDirection(new Vec3(0, 0, -1));
                    var length = forward.Length;
                    var direction = length > 0 ? forward * (1 / length) : new Vec3(0, 0, -1);
                    lights.Add(new Light(ToUInt128(entity.Id), kind, Floats(transform.T), Floats(direction), [(float)color.R, (float)color.G, (float)color.B], (float)(component.Get<FloatValue>(LightSchema.RangeName)?.Item ?? 10), (float)(component.Get<FloatValue>(LightSchema.AngleName)?.Item ?? 45)));
                }
            }
        }

        return Packet(world, frame, draws, lights, fullReload);
    }

    /// <summary>A packet around a scene. The kept packets of <see cref="ScenePackets"/> are made here too, around the scene they kept.</summary>
    internal static RenderPacket Packet(World world, ulong frame, IReadOnlyList<Draw> draws, IReadOnlyList<Light> lights, bool fullReload) =>
        new(RenderPacket.CurrentVersion, frame, world.Tick, 1, fullReload ? PacketFlags.FullReload : PacketFlags.None, draws, lights, [], [], []);

    public static UInt128 ToUInt128(ElementId id) => new(id.Upper, id.Lower);

    public static ElementId ToElementId(UInt128 id) => new((ulong)(id >> 64), (ulong)id);

    private static float[] Floats(Vec3 v) => [(float)v.X, (float)v.Y, (float)v.Z];
}
