using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Presentation;

namespace Hearth.Kernel.Tests;

/// <summary>
/// A still scene's packet stands: the scene is built once for each viewer and kept while nothing in the world changes.
/// </summary>
public class ScenePacketTests
{
    private static Entity Chair(World world, ElementId parent, string name, ResidentId actor, LayerId? layer = null)
    {
        var chair = Scene.Add(world, parent, name, actor, layer);
        Scene.Attach(world, chair, "core.mesh", actor, layer, new Dictionary<int, Value> { [MeshSchema.MeshField] = new AssetValue(ContentHash.Of(name), "glb") });
        return chair;
    }

    [Fact]
    public void A_still_scene_is_built_once_and_kept()
    {
        var (world, maker, room) = Scene.Build();
        for (var i = 0; i < 20; i++)
        {
            Chair(world, room.Id, $"Chair {i}", maker.Id);
        }

        var packets = new ScenePackets();
        var first = packets.Next(world, 1, fullReload: true);
        var second = packets.Next(world, 2);
        var third = packets.Next(world, 3);

        Assert.Equal(20, first.Draws.Count);
        Assert.Same(first.Draws, second.Draws);
        Assert.Same(first.Lights, third.Lights);
        Assert.Equal(PacketFlags.FullReload, first.Flags);
        Assert.Equal(PacketFlags.None, second.Flags);
        Assert.Equal(2UL, second.Frame);
        Assert.Equal((3L, 1L), packets.Count);
    }

    [Fact]
    public void A_change_builds_the_scene_again_and_shows_it()
    {
        var (world, maker, room) = Scene.Build();
        var chair = Chair(world, room.Id, "Chair", maker.Id);
        var packets = new ScenePackets();
        var before = packets.Next(world, 1);
        Assert.Equal(0f, before.Draws[0].Transform[9]);

        Scene.Set(world, chair.Id, EntitySchema.PositionField, new VectorValue(1, 2, 3), maker.Id);
        var after = packets.Next(world, 2);

        Assert.NotSame(before.Draws, after.Draws);
        Assert.Equal(1f, after.Draws[0].Transform[9]);
        Assert.Equal((2L, 2L), packets.Count);
    }

    [Fact]
    public void Each_viewer_sees_their_own_scene()
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("Builder", TrustTier.Attested);
        world.Join(agent);
        var draft = world.OpenDraft(agent.Id);
        Chair(world, room.Id, "Maker's chair", maker.Id);
        var packets = new ScenePackets();
        var makerView = world.View(maker.Id);
        var agentView = world.View(agent.Id);

        var makers = packets.Next(world, 1, makerView);
        var agents = packets.Next(world, 2, agentView);
        Assert.Single(makers.Draws);
        Assert.Single(agents.Draws);

        // The agent's draft is their own to see. The revision moved, so the maker's scene builds again and shows the same thing.
        Chair(world, room.Id, "Draft chair", agent.Id, draft.Id);
        makers = packets.Next(world, 3, makerView);
        agents = packets.Next(world, 4, agentView);
        Assert.Single(makers.Draws);
        Assert.Equal(2, agents.Draws.Count);
        Assert.Same(agents.Draws, packets.Next(world, 5, agentView).Draws);
        Assert.Equal((5L, 4L), packets.Count);
    }

    [Fact]
    public void Another_world_is_another_scene()
    {
        var (world, maker, room) = Scene.Build();
        Chair(world, room.Id, "Chair", maker.Id);
        var other = Scene.Build();
        var packets = new ScenePackets();
        var first = packets.Next(world, 1);

        var second = packets.Next(other.World, 2);

        Assert.NotSame(first.Draws, second.Draws);
        Assert.Empty(second.Draws);
        Assert.Equal((2L, 2L), packets.Count);
    }

    [Fact]
    public void The_revision_counts_every_change_and_nothing_else()
    {
        var (world, maker, room) = Scene.Build();
        var start = world.Revision;
        _ = world.ContentHash;
        _ = PacketBuilder.Build(world, 1);
        Assert.Equal(start, world.Revision);

        var chair = Chair(world, room.Id, "Chair", maker.Id);
        var afterAdd = world.Revision;
        Assert.True(afterAdd > start);

        Scene.Set(world, chair.Id, EntitySchema.PositionField, new VectorValue(1, 1, 1), maker.Id);
        Assert.True(world.Revision > afterAdd);

        var removed = world.Revision;
        world.Commit(new RemoveEntity(chair.Id), maker.Id, LayerId.Session);
        Assert.True(world.Revision > removed);
        AssertKept(world);
    }

    private static void AssertKept(World world)
    {
        Assert.Equal(world.ContentHashFromScratch(), world.ContentHash);
    }
}
