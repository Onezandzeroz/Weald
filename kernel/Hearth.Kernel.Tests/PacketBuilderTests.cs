using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Presentation;

namespace Hearth.Kernel.Tests;

/// <summary>
/// The packet builder is the one place the kernel meets the presentation contract. These tests pin
/// what crosses: transforms and content addresses, never components, schemas or logic.
/// </summary>
public class PacketBuilderTests
{
    private static readonly ContentHash MeshA = ContentHash.Of("mesh-a");

    private static readonly ContentHash Material = ContentHash.Of("material-red");

    [Fact]
    public void A_mesh_becomes_a_draw_with_its_world_transform()
    {
        var (world, maker, room) = Scene.Build();
        var table = Scene.Add(world, room.Id, "Table", maker.Id);
        Scene.Set(world, table.Id, EntitySchema.PositionField, new VectorValue(1, 0.5, -2), maker.Id);
        AttachMesh(world, maker.Id, table, MeshA);

        var packet = PacketBuilder.Build(world, 7);

        var draw = Assert.Single(packet.Draws);
        Assert.Equal(PacketBuilder.ToUInt128(table.Id), draw.EntityId);
        Assert.Equal(MeshA.ToPresentationAddress(), draw.MeshHash);
        Assert.Equal(UInt128.Zero, draw.MaterialHash);
        // core.mesh casts shadows by default.
        Assert.Equal(DrawFlags.CastsShadow, draw.Flags);
        Assert.Equal(table.Id, PacketBuilder.ToElementId(draw.EntityId));
        Assert.Equal(new float[] { 1, 0, 0, 0, 1, 0, 0, 0, 1, 1, (float)0.5, -2 }, draw.Transform);
        Assert.Empty(packet.Lights);
        Assert.Equal(7ul, packet.Frame);
        Assert.Equal(world.Tick, packet.Tick);
        Assert.Empty(packet.Poses);
        Assert.Empty(packet.Ui);
        Assert.Empty(packet.Particles);
    }

    [Fact]
    public void Child_transforms_compose_through_the_tree()
    {
        var (world, maker, room) = Scene.Build();
        Scene.Set(world, room.Id, EntitySchema.PositionField, new VectorValue(10, 0, 0), maker.Id);
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        Scene.Set(world, lamp.Id, EntitySchema.PositionField, new VectorValue(0, 2, 0), maker.Id);
        AttachMesh(world, maker.Id, lamp, MeshA);

        var draw = Assert.Single(PacketBuilder.Build(world, 1).Draws);
        Assert.Equal(new float[] { 1, 0, 0, 0, 1, 0, 0, 0, 1, 10, 2, 0 }, draw.Transform);
    }

    [Fact]
    public void A_light_points_down_its_local_minus_z()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        Scene.Set(world, lamp.Id, EntitySchema.RotationField, new QuaternionValue(0, 0.7071067811865476, 0, 0.7071067811865476), maker.Id);
        var light = Scene.Attach(world, lamp, "core.light", maker.Id);
        var schema = light.Schema!;
        Scene.Set(world, light.Id, Scene.Field(schema, "kind"), new EnumValue("spot"), maker.Id);
        Scene.Set(world, light.Id, Scene.Field(schema, "color"), new ColorValue(1, 0, 0, 1), maker.Id);
        Scene.Set(world, light.Id, Scene.Field(schema, "range"), new FloatValue(12.5), maker.Id);

        var packet = PacketBuilder.Build(world, 1);
        var entry = Assert.Single(packet.Lights);
        Assert.Equal(LightKind.Spot, entry.Kind);
        Assert.Equal(PacketBuilder.ToUInt128(lamp.Id), entry.EntityId);
        Assert.Equal(new float[] { 1, 0, 0 }, entry.Color);
        Assert.Equal(12.5f, entry.Range);
        // A quarter turn about Y takes -Z to -X.
        Assert.Equal(-1f, entry.Direction[0], 6);
        Assert.Equal(0f, entry.Direction[1], 6);
        Assert.Equal(0f, entry.Direction[2], 6);
        Assert.Equal(new float[] { 0, 0, 0 }, entry.Position);
        Assert.Empty(packet.Draws);
    }

    [Fact]
    public void Inactive_entities_are_never_drawn()
    {
        var (world, maker, room) = Scene.Build();
        var chair = Scene.Add(world, room.Id, "Chair", maker.Id);
        AttachMesh(world, maker.Id, chair, MeshA);
        Scene.Set(world, chair.Id, EntitySchema.ActiveField, new BoolValue(false), maker.Id);

        var packet = PacketBuilder.Build(world, 1);
        Assert.Empty(packet.Draws);
        Assert.Empty(packet.Lights);
    }

    [Fact]
    public void A_component_whose_schema_this_build_does_not_know_draws_nothing()
    {
        var (world, maker, room) = Scene.Build();
        var table = Scene.Add(world, room.Id, "Table", maker.Id);
        // No schema named core.hologram is registered, so the component loads dormant and keeps its bytes.
        var dormant = Scene.Attach(world, table, "core.hologram", maker.Id, fields: new Dictionary<int, Value>
        {
            [1] = new StringValue("kept"),
        });

        Assert.True(dormant.Dormant);
        Assert.Empty(PacketBuilder.Build(world, 1).Draws);
        Assert.Empty(PacketBuilder.Build(world, 1).Lights);
        Assert.Equal(new RawValue("""{"kind":"string","value":"kept"}"""), dormant.Fields.Get(1));
    }

    [Fact]
    public void A_packet_carries_material_and_flags_when_the_component_says_so()
    {
        var (world, maker, room) = Scene.Build();
        var glass = Scene.Add(world, room.Id, "Glass", maker.Id);
        var meshSchema = world.Schemas.Latest("core.mesh", 1)!;
        Scene.Attach(world, glass, "core.mesh", maker.Id, fields: new Dictionary<int, Value>
        {
            [Scene.Field(meshSchema, "mesh")] = new AssetValue(MeshA, "hmesh"),
            [Scene.Field(meshSchema, "material")] = new AssetValue(Material, "hmat"),
            [Scene.Field(meshSchema, "transparent")] = new BoolValue(true),
            [Scene.Field(meshSchema, "castsShadow")] = new BoolValue(true),
        });

        var draw = Assert.Single(PacketBuilder.Build(world, 3).Draws);
        Assert.Equal(Material.ToPresentationAddress(), draw.MaterialHash);
        Assert.Equal(DrawFlags.Transparent | DrawFlags.CastsShadow, draw.Flags);
        Assert.Equal(PacketFlags.None, PacketBuilder.Build(world, 3).Flags);
        Assert.Equal(PacketFlags.FullReload, PacketBuilder.Build(world, 3, fullReload: true).Flags);
    }

    [Fact]
    public void The_shared_world_does_not_see_a_draft_and_the_drafter_does()
    {
        var (world, maker, room) = Scene.Build();
        var draft = world.OpenDraft(maker.Id);
        var ghost = Scene.Add(world, room.Id, "GhostChair", maker.Id, draft.Id);
        AttachMesh(world, maker.Id, ghost, MeshA, draft.Id);

        // Shared state: nothing yet.
        Assert.Empty(PacketBuilder.Build(world, 1).Draws);

        // The maker's own view: their draft on top of the shared state.
        var view = world.View(maker.Id);
        var own = Assert.Single(PacketBuilder.Build(world, 1, view).Draws);
        Assert.Equal(PacketBuilder.ToUInt128(ghost.Id), own.EntityId);

        // Another resident's view does not include the maker's draft.
        var guest = Resident.Human("Tavi", Role.Visitor);
        world.Join(guest);
        Assert.Empty(PacketBuilder.Build(world, 1, world.View(guest.Id)).Draws);

        // The built packet decodes again through the contract.
        var bytes = PacketBuilder.Build(world, 1, view).ToArray();
        Assert.True(RenderPacket.TryRead(bytes, out var back, out var error), error);
        Assert.Single(back.Draws);
    }

    [Fact]
    public void A_draft_opinion_on_a_shared_entity_shows_in_the_drafter_s_packet_only()
    {
        var (world, maker, room) = Scene.Build();
        var chair = Scene.Add(world, room.Id, "Chair", maker.Id);
        AttachMesh(world, maker.Id, chair, MeshA);
        var draft = world.OpenDraft(maker.Id);
        Scene.Set(world, chair.Id, EntitySchema.PositionField, new VectorValue(5, 0, 0), maker.Id, draft.Id);

        var moved = Assert.Single(PacketBuilder.Build(world, 1, world.View(maker.Id)).Draws);
        var shared = Assert.Single(PacketBuilder.Build(world, 1).Draws);
        Assert.Equal(5f, moved.Transform[9]);
        Assert.Equal(0f, shared.Transform[9]);
    }

    [Fact]
    public void Element_ids_survive_the_trip_through_the_packet_id_space()
    {
        for (var i = 0; i < 100; i++)
        {
            var id = ElementId.New();
            Assert.Equal(id, PacketBuilder.ToElementId(PacketBuilder.ToUInt128(id)));
        }
    }

    private static void AttachMesh(World world, ResidentId actor, Entity entity, ContentHash mesh, LayerId? layer = null)
    {
        var schema = world.Schemas.Latest("core.mesh", 1)!;
        Scene.Attach(world, entity, "core.mesh", actor, layer, new Dictionary<int, Value>
        {
            [Scene.Field(schema, "mesh")] = new AssetValue(mesh, "hmesh"),
        });
    }
}
