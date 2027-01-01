using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

/// <summary>
/// The content hash is a trie kept up to date as the world changes. The check on the kept trie is one built from
/// the state as it stands, after every kind of change the world can take.
/// </summary>
public class ContentHashTests
{
    /// <summary>
    /// The kept trie was built in the order the world changed; the fresh one in the order the world enumerates.
    /// Their roots agree only if the trie's shape follows from the ids and the content alone.
    /// </summary>
    private static void AssertKept(World world)
    {
        Assert.Equal(world.ContentHashFromScratch(), world.ContentHash);
    }

    private static Entity Pick(Random random, World world, bool shared)
    {
        var pool = world.Descendants(world.Root).Where(e => !shared || !world.BornIn(e.Id).IsDraft).ToArray();
        return pool[random.Next(pool.Length)];
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void The_kept_trie_equals_one_built_from_the_state_after_any_sequence_of_changes(int seed)
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("Builder", TrustTier.Attested);
        world.Join(agent);
        var random = new Random(seed);
        var draft = world.OpenDraft(agent.Id);

        for (var step = 0; step < 200; step++)
        {
            switch (random.Next(12))
            {
                case 0:
                case 1:
                    world.Commit(new AddEntity(Pick(random, world, true).Id, Name: $"Thing {step}"), maker.Id, LayerId.Session);
                    break;
                case 2:
                    world.Commit(new AddEntity(Pick(random, world, true).Id, Name: "Draft thing"), agent.Id, draft.Id);
                    break;
                case 3:
                    world.Commit(new AddComponent(Pick(random, world, true).Id, "core.light", 1), maker.Id, LayerId.Session);
                    break;
                case 4:
                    world.Commit(new AddComponent(Pick(random, world, true).Id, "core.toggle", 1), agent.Id, draft.Id);
                    break;
                case 5:
                    world.Commit(new SetField(Pick(random, world, true).Id, EntitySchema.PositionField, new VectorValue(step, 1, 2)), maker.Id, LayerId.Session);
                    break;
                case 6:
                    // An opinion in a draft about a shared element changes nothing shared until promotion.
                    world.Commit(new SetField(Pick(random, world, false).Id, EntitySchema.PositionField, new VectorValue(step, 3, 4)), agent.Id, draft.Id);
                    break;
                case 7:
                    var target = Pick(random, world, true);
                    if (target.Id != room.Id && target.Id != world.Root)
                    {
                        world.Commit(new RemoveEntity(target.Id), maker.Id, LayerId.Session);
                    }

                    break;
                case 8:
                    var owner = Pick(random, world, true);
                    var component = world.ComponentsOf(owner).ToArray();
                    if (component.Length > 0)
                    {
                        world.Commit(new RemoveComponent(component[random.Next(component.Length)].Id), maker.Id, LayerId.Session);
                    }

                    break;
                case 9:
                    var moved = Pick(random, world, true);
                    var parent = Pick(random, world, true);
                    if (moved.Id != room.Id && moved.Id != world.Root && parent.Id != moved.Id && world.Descendants(moved.Id).All(d => d.Id != parent.Id))
                    {
                        world.Commit(new SetField(moved.Id, EntitySchema.ParentField, new RefValue(parent.Id)), maker.Id, LayerId.Session);
                    }

                    break;
                case 10:
                    world.Promote(agent.Id, maker.Id);
                    draft = world.OpenDraft(agent.Id);
                    break;
                case 11:
                    if (step % 4 == 0)
                    {
                        world.Commit(new SetField(world.Root, EntitySchema.NameField, new StringValue($"World {step}")), maker.Id, LayerId.Session);
                    }
                    else
                    {
                        world.Undo(maker.Id);
                    }

                    break;
            }

            AssertKept(world);
            if (step % 25 == 0)
            {
                // A world written out and read back is the same world, built in another order.
                var copy = WorldJson.Parse(WorldJson.Serialize(world)).Value;
                Assert.Equal(world.ContentHash, copy.ContentHash);
                AssertKept(copy);
            }
        }
    }

    [Fact]
    public void Ids_that_share_a_long_prefix_find_and_lose_their_leaves_alike()
    {
        var (world, maker, room) = Scene.Build();
        var ids = new List<ElementId>();
        for (var i = 1; i <= 120; i++)
        {
            var id = new ElementId(0, (ulong)i);
            world.Commit(new AddEntity(room.Id, Id: id, Name: $"Chair {i}"), maker.Id, LayerId.Session);
            ids.Add(id);
        }

        AssertKept(world);

        // Every other leaf goes, so the chains between the rest give leaves back and take them again.
        foreach (var id in ids.Where((_, index) => index % 2 == 0))
        {
            world.Commit(new RemoveEntity(id), maker.Id, LayerId.Session);
            AssertKept(world);
        }

        foreach (var id in ids.Where((_, index) => index % 3 == 0))
        {
            world.Commit(new AddEntity(room.Id, Id: id, Name: "Again"), maker.Id, LayerId.Session);
            AssertKept(world);
        }

        Assert.Equal(81, world.Descendants(room.Id).Count());
    }

    [Fact]
    public void A_change_costs_its_own_leaf_and_the_nodes_above_it()
    {
        var (world, maker, room) = Scene.Build();
        var chairs = new List<Entity>();
        for (var i = 0; i < 500; i++)
        {
            chairs.Add(Scene.Add(world, room.Id, $"Chair {i}", maker.Id));
            Scene.Attach(world, chairs[i], "core.toggle", maker.Id);
        }

        _ = world.ContentHash;
        Assert.Equal(1002, world.ContentHashCost.Leaves);

        Scene.Set(world, chairs[7].Id, EntitySchema.PositionField, new VectorValue(1, 2, 3), maker.Id);
        _ = world.ContentHash;
        Assert.Equal(1, world.ContentHashCost.Leaves);
        Assert.InRange(world.ContentHashCost.Nodes, 1, 32);
        var once = world.ContentHashCost;

        // Reading again with nothing changed does nothing.
        _ = world.ContentHash;
        Assert.Equal(once, world.ContentHashCost);

        // An entity joins: its leaf and its parent's list.
        Scene.Add(world, room.Id, "Table", maker.Id);
        _ = world.ContentHash;
        Assert.Equal(2, world.ContentHashCost.Leaves);

        // An entity with a component leaves: both leaves and the parent's list.
        world.Commit(new RemoveEntity(chairs[9].Id), maker.Id, LayerId.Session);
        _ = world.ContentHash;
        Assert.Equal(3, world.ContentHashCost.Leaves);
        AssertKept(world);

        // Renaming the world reaches the header through the root.
        world.Commit(new SetField(world.Root, EntitySchema.NameField, new StringValue("Named")), maker.Id, LayerId.Session);
        _ = world.ContentHash;
        Assert.Equal(1, world.ContentHashCost.Leaves);
        AssertKept(world);
    }

    [Fact]
    public void A_drafts_opinion_changes_nothing_shared_until_it_is_promoted()
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("Builder", TrustTier.Attested);
        world.Join(agent);
        var draft = world.OpenDraft(agent.Id);
        var before = world.ContentHash;
        var beforeText = WorldJson.Serialize(world);

        Scene.Set(world, room.Id, EntitySchema.PositionField, new VectorValue(0, 5, 0), agent.Id, draft.Id);
        var desk = Scene.Add(world, room.Id, "Draft Desk", agent.Id, draft.Id);
        Scene.Attach(world, desk, "core.toggle", agent.Id, draft.Id);
        Assert.Equal(before, world.ContentHash);
        AssertKept(world);

        var report = world.Promote(agent.Id, maker.Id);
        Assert.True(report.IsOk, report.IsError ? report.Error.Message : string.Empty);
        Assert.NotEqual(before, world.ContentHash);
        AssertKept(world);

        // The desk, its component, the room's list and the room's moved position are what the promotion changed.
        var asItWas = WorldJson.Parse(beforeText).Value;
        Assert.Contains(desk.Id, world.DifferencesFrom(asItWas));
        Assert.Contains(room.Id, world.DifferencesFrom(asItWas));
    }

    [Fact]
    public void Two_worlds_are_compared_to_find_where_they_differ()
    {
        var (world, maker, room) = Scene.Build();
        var chair = Scene.Add(world, room.Id, "Chair", maker.Id);
        var other = WorldJson.Parse(WorldJson.Serialize(world)).Value;
        Assert.Equal(world.ContentHash, other.ContentHash);
        Assert.Empty(world.DifferencesFrom(other));

        Scene.Set(world, chair.Id, EntitySchema.PositionField, new VectorValue(1, 1, 1), maker.Id);
        var light = Scene.Attach(world, room, "core.light", maker.Id);
        var expected = new[] { chair.Id, room.Id, light.Id }.Order().ToArray();
        Assert.Equal(expected, world.DifferencesFrom(other).Order().ToArray());
        Assert.Equal(expected, other.DifferencesFrom(world).Order().ToArray());

        world.Commit(new RemoveEntity(chair.Id), maker.Id, LayerId.Session);
        Assert.Contains(chair.Id, world.DifferencesFrom(other));

        world.Commit(new SetField(world.Root, EntitySchema.NameField, new StringValue("Named")), maker.Id, LayerId.Session);
        Assert.Contains(world.Root, world.DifferencesFrom(other));

        // Two worlds made separately have different roots, which is where they differ first.
        var stranger = Scene.Build().World;
        Assert.Contains(world.Root, world.DifferencesFrom(stranger));
        Assert.Contains(stranger.Root, world.DifferencesFrom(stranger));
    }
}
