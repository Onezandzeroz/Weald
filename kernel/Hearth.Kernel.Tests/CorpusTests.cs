using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Presentation;
using Hearth.Presentation;

namespace Hearth.Kernel.Tests;

/// <summary>
/// Charter commitment 7: the corpus loads. This is the test that fails when the canonical form,
/// the value encoding or the loader changes, which is exactly when someone should be asked why.
/// </summary>
public class CorpusTests
{
    private static string Fixture => TestRepo.CorpusPath("worlds", "first-light", "world.body.json");

    private static string FrozenHash => File.ReadAllText(TestRepo.CorpusPath("worlds", "first-light", "world.sha256")).Trim();

    [Fact]
    public void The_fixture_loads_and_hashes_to_its_frozen_hash()
    {
        var loaded = WorldJson.Parse(File.ReadAllText(Fixture));

        Assert.True(loaded.IsOk, loaded.IsError ? loaded.Error!.ToString() : "ok");
        Assert.Equal(FrozenHash, WorldJson.DocumentHash(loaded.Value).ToString());

        // The state's own hash is pinned too: it is the identity of the state, and a change in how it is taken is a change every saved session would see.
        Assert.Equal("30501ef04189f4408f7fcac8eedbe660f1d5bd385d59d1ac29300986371debd8", WorldJson.Hash(loaded.Value).ToString());
        Assert.Equal(WorldJson.Hash(loaded.Value), loaded.Value.ContentHashFromScratch());
    }

    [Fact]
    public void The_fixture_has_the_shape_its_readme_describes()
    {
        var world = WorldJson.Parse(File.ReadAllText(Fixture)).Value;

        Assert.Equal("First Light", world.Name);
        Assert.Equal(5, world.EntityCount);
        var root = world.GetEntity(world.Root)!;
        Assert.Equal("First Light", root.Name);
        var room = Assert.Single(world.Children(root));
        Assert.Equal("Room", room.Name);
        var names = world.Descendants(world.Root).Select(static e => e.Name).ToArray();
        // Sibling order is the order the fixture declares, not identifier order.
        Assert.Equal(["First Light", "Room", "Floor", "Table", "Lamp"], names);
        Assert.Equal(4, world.Descendants(world.Root).Sum(static e => e.Components.Count));
    }

    [Fact]
    public void Round_trip_is_byte_identical_and_layout_independent()
    {
        var json = File.ReadAllText(Fixture);
        var world = WorldJson.Parse(json).Value;

        // Charter commitment 3: parse(print(w)) == w and equal hashes.
        var printed = WorldJson.Serialize(world);
        var again = WorldJson.Parse(printed).Value;
        Assert.Equal(printed, WorldJson.Serialize(again));
        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(again));

        // Layout is not content: the same elements in another order hash the same.
        var shuffled = WorldLayout.Shuffle(json);
        Assert.NotEqual(json, shuffled);
        var relaid = WorldJson.Parse(shuffled).Value;
        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(relaid));
    }

    [Fact]
    public void The_fixture_projects_to_a_packet_with_three_draws_and_one_light()
    {
        var world = WorldJson.Parse(File.ReadAllText(Fixture)).Value;

        var packet = PacketBuilder.Build(world, 1);

        Assert.Equal(3, packet.Draws.Count);
        Assert.Single(packet.Lights);
        Assert.Equal(PacketFlags.None, packet.Flags);
        Assert.True(RenderPacket.TryRead(packet.ToArray(), out var back, out var error), error);
        Assert.Equal(3, back.Draws.Count);
    }

    [Fact]
    public void The_fixture_replays_its_chronicle_exactly()
    {
        var json = File.ReadAllText(Fixture);
        var world = WorldJson.Parse(json).Value;

        // Loading is not a commit, so the chronicle starts empty; a write from here is replayable.
        Assert.Equal(0ul, world.Chronicle.LastSequence);
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var lamp = world.GetEntity(ElementId.Parse("018bcfe5680000000000000000000005"))!;
        world.Commit(new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(1, 1, 1)), maker.Id, LayerId.Session);

        var replayed = WorldJson.Parse(json).Value;
        replayed.Join(Resident.Human("Mira", Role.Maker).CopyId(maker.Id));
        replayed.Replay(world.Chronicle.Since(0).ToList());
        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(replayed));
    }
}

/// <summary>Rewrites a world document with its arrays reversed, as a different writer might lay it out.</summary>
internal static class WorldLayout
{
    public static string Shuffle(string json)
    {
        using var document = System.Text.Json.JsonDocument.Parse(json);
        using var buffer = new System.IO.MemoryStream();
        using var writer = new System.Text.Json.Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        foreach (var property in document.RootElement.EnumerateObject().Reverse())
        {
            writer.WritePropertyName(property.Name);
            if (property.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                writer.WriteStartArray();
                foreach (var item in property.Value.EnumerateArray().Reverse())
                {
                    item.WriteTo(writer);
                }

                writer.WriteEndArray();
            }
            else
            {
                property.Value.WriteTo(writer);
            }
        }

        writer.WriteEndObject();
        writer.Flush();
        return System.Text.Encoding.UTF8.GetString(buffer.ToArray());
    }
}
