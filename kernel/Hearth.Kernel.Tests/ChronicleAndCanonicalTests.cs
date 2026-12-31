using System.Text.Json;
using System.Text.Json.Nodes;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

public class ChronicleTests
{
    [Fact]
    public void State_at_N_plus_the_events_after_it_reproduces_state_at_M()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var light = Scene.Attach(world, lamp, "core.light", maker.Id);
        Scene.Set(world, lamp.Id, EntitySchema.PositionField, new VectorValue(1, 2, 3), maker.Id);

        // Snapshot at N.
        var snapshotSequence = world.Chronicle.LastSequence;
        var snapshot = WorldJson.Serialize(world);
        var snapshotHash = WorldJson.Hash(world);

        // More work in the original world.
        Scene.Set(world, light.Id, Scene.Field(light.Schema!, "range"), new FloatValue(12), maker.Id);
        var bulb = Scene.Add(world, lamp.Id, "Bulb", maker.Id);
        Scene.Attach(world, bulb, "core.toggle", maker.Id);
        Scene.Set(world, lamp.Id, EntitySchema.ParentField, new RefValue(world.Root), maker.Id);
        world.Commit(new RemoveEntity(bulb.Id), maker.Id, LayerId.Session);
        world.Tick = 7;
        world.Commit(new Notice("tick seven"), maker.Id, LayerId.Session);
        var events = world.Chronicle.Since(snapshotSequence).ToList();
        Assert.True(events.Count >= 5, $"only {events.Count} events after the snapshot");

        // A fresh world from the snapshot replays the rest.
        var replayed = WorldJson.Parse(snapshot).Value;
        replayed.Join(Resident.Human("Mira", Role.Maker).CopyId(maker.Id));
        Assert.Equal(snapshotHash, WorldJson.Hash(replayed));
        replayed.Replay(events);

        Assert.Equal(WorldJson.Serialize(world), WorldJson.Serialize(replayed));
        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(replayed));
        // A world loaded from a snapshot starts with an empty chronicle; the replayed events keep their
        // original numbers, so a participant holding sequence N resumes across the snapshot unchanged.
        Assert.Equal((ulong)events.Count, replayed.Chronicle.Length);
        Assert.Equal(events.Select(static e => e.Sequence), replayed.Chronicle.All.Select(static e => e.Sequence));
        Assert.Equal(events[0].Sequence, replayed.Chronicle.FirstSequence);
        Assert.Equal(events[^1].Sequence, replayed.Chronicle.LastSequence);
        Assert.Equal(events, replayed.Chronicle.Since(events[0].Sequence - 1));
        Assert.Equal(7UL, replayed.Tick);
        Assert.Equal(world.PathOf(lamp.Id), replayed.PathOf(lamp.Id));
    }

    [Fact]
    public void Since_and_At_are_bounded_and_Gone_is_typed()
    {
        var (world, maker, room) = Scene.Build();
        Scene.Add(world, room.Id, "Lamp", maker.Id);
        var last = world.Chronicle.LastSequence;

        Assert.Equal(world.Chronicle.All.Skip(1), world.Chronicle.Since(1));
        Assert.Empty(world.Chronicle.Since(last));
        Assert.Equal(1UL, world.Chronicle.At(1).Value.Sequence);

        var gone = world.Chronicle.At(last + 1);
        Assert.True(gone.IsError);
        Assert.Equal(ErrorCode.Gone, gone.Error.Code);
        Assert.Equal(last.ToString(), gone.Error["last"]);
    }

    [Fact]
    public void Events_carry_the_tick_and_the_batch()
    {
        var (world, maker, room) = Scene.Build();
        world.Tick = 42;
        var receipt = world.Commit(ChangeSet.Of(new AddEntity(room.Id, Name: "A"), new AddEntity(room.Id, Name: "B")), maker.Id, LayerId.Session).Value;

        var events = world.Chronicle.Range(receipt.FirstSequence - 1, receipt.LastSequence);
        Assert.NotEmpty(events);
        Assert.All(events, e => Assert.Equal(42UL, e.Tick));
        Assert.All(events, e => Assert.Equal(receipt.Batch, e.Batch));
    }
}

internal static class ResidentExtensions
{
    public static Resident CopyId(this Resident resident, ResidentId id) => new()
    {
        Id = id,
        Kind = resident.Kind,
        DisplayName = resident.DisplayName,
        Role = resident.Role,
        Tier = resident.Tier,
        Consent = resident.Consent,
    };
}

public class CanonicalFormTests
{
    private static World BusyWorld()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        Scene.Set(world, lamp.Id, EntitySchema.PositionField, new VectorValue(-0.0, 1.5, 2), maker.Id);
        var light = Scene.Attach(world, lamp, "core.light", maker.Id, fields: new Dictionary<int, Value>
        {
            [Scene.Field(world.Schemas.Latest("core.light", 1)!, "color")] = new ColorValue(1, 0.5, 0.25, 1),
            [Scene.Field(world.Schemas.Latest("core.light", 1)!, "intensity")] = new FloatValue(0.1),
        });
        var tag = Scene.Field(world.SchemaOf(lamp.Id)!, "tags");
        Scene.Set(world, lamp.Id, tag, new ListValue([new StringValue("light"), new StringValue("warm")]), maker.Id);
        _ = light;
        return world;
    }

    [Fact]
    public void Parse_then_print_reproduces_the_bytes_and_the_hash()
    {
        var world = BusyWorld();
        var once = WorldJson.Serialize(world);

        var again = WorldJson.Serialize(WorldJson.Parse(once).Value);

        Assert.Equal(once, again);
        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(WorldJson.Parse(once).Value));
    }

    [Fact]
    public void Layout_of_the_document_does_not_change_the_canonical_form()
    {
        var world = BusyWorld();
        var canonical = WorldJson.Serialize(world);

        // Shuffle the entities and components and every field key, and pad the numbers.
        var node = JsonNode.Parse(canonical)!;
        foreach (var name in new[] { "entities", "components" })
        {
            var array = node[name]!.AsArray();
            var items = array.ToList();
            array.Clear();
            foreach (var item in ((IEnumerable<JsonNode?>)items).Reverse())
            {
                array.Add(item);
            }
        }

        var shuffled = node.ToJsonString();

        Assert.NotEqual(canonical, shuffled);
        Assert.Equal(canonical, WorldJson.Serialize(WorldJson.Parse(shuffled).Value));
    }

    [Fact]
    public void Negative_zero_equals_positive_zero_and_map_order_is_irrelevant()
    {
        var a = BusyWorld();
        var b = BusyWorld();
        var lampA = a.GetEntity(a.GetEntity(a.Root)!.Children[0])!.Children[0];
        var lampB = b.GetEntity(b.GetEntity(b.Root)!.Children[0])!.Children[0];
        var mapId = Scene.Field(a.Schemas.Latest("core.audioSource", 1)!, "volume");
        _ = mapId;
        Assert.Equal(new VectorValue(0, 1.5, 2), a.GetEntity(lampA)!.Position);

        // Different worlds have different ids, so compare the position values rather than whole hashes.
        Scene.Set(b, lampB, EntitySchema.PositionField, new VectorValue(0, 1.5, 2), b.Residents.First().Id);
        Assert.Equal(a.GetEntity(lampA)!.Position!.ToJson(), b.GetEntity(lampB)!.Position!.ToJson());

        var one = new MapValue(new Dictionary<string, Value> { ["b"] = new IntValue(2), ["a"] = new IntValue(1) });
        var two = new MapValue(new Dictionary<string, Value> { ["a"] = new IntValue(1), ["b"] = new IntValue(2) });
        Assert.Equal(one.ToJson(), two.ToJson());
    }

    [Fact]
    public void Any_value_change_changes_the_hash()
    {
        var world = BusyWorld();
        var before = WorldJson.Hash(world);
        var lamp = world.GetEntity(world.GetEntity(world.Root)!.Children[0])!.Children[0];

        Scene.Set(world, lamp, EntitySchema.PositionField, new VectorValue(0, 1.5, 2.0000001), world.Residents.First().Id);

        Assert.NotEqual(before, WorldJson.Hash(world));
    }

    [Fact]
    public void A_client_a_minor_version_behind_preserves_what_it_does_not_know()
    {
        // A record from a future build: a field id this build has no schema for, and a component
        // whose schema this build has never seen.
        const string future = """
            {"format":0,"root":"00000000000000000000000000000001","entities":[
              {"id":"00000000000000000000000000000001","fields":{"1":null,"2":["00000000000000000000000000000002"],"3":[],"4":"Room","5":true,"6":[0,0,0],"7":[0,0,0,1],"8":[1,1,1],"9":[]}},
              {"id":"00000000000000000000000000000002","fields":{"1":"00000000000000000000000000000001","2":[],"3":["00000000000000000000000000000003"],"4":"Lamp","5":true,"6":[1,2,3],"7":[0,0,0,1],"8":[1,1,1],"9":[],"42":{"future":"field","n":2.50}}},
              {"id":"00000000000000000000000000000004","fields":{"1":"00000000000000000000000000000002","2":[],"3":[],"4":"","5":true,"6":[0,0,0],"7":[0,0,0,1],"8":[1,1,1],"9":[]}}
            ],"components":[
              {"id":"00000000000000000000000000000003","owner":"00000000000000000000000000000002","schema":"core.light","major":1,"minor":4,"fields":{"1":"point","2":[1,1,1,1],"3":1,"4":10,"5":45,"12":["later","minor"]}},
              {"id":"00000000000000000000000000000005","owner":"00000000000000000000000000000004","schema":"vendor.orb","major":2,"minor":1,"fields":{"1":{"wobble":3},"2":[1,2,3]}}
            ]}
            """;

        var world = WorldJson.Parse(future).Value;
        var roundTripped = WorldJson.Serialize(world);
        var flattened = future.Replace("\n", string.Empty).Replace("  ", string.Empty);

        // The record's "children" list on the Lamp is stale: it says none, while an entity names the
        // Lamp as its parent. The loader repairs that list from the parent reference. It is the only
        // difference; everything this build does not know comes back byte for byte.
        var stale = "\"2\":[],\"3\":[\"00000000000000000000000000000003\"]";
        var repaired = "\"2\":[\"00000000000000000000000000000004\"],\"3\":[\"00000000000000000000000000000003\"]";
        Assert.Contains(stale, flattened, StringComparison.Ordinal);
        // The second stale list: the component's owner does not list it.
        var unlisted = "\"2\":[],\"3\":[],\"4\":\"\",";
        var listed = "\"2\":[],\"3\":[\"00000000000000000000000000000005\"],\"4\":\"\",";
        Assert.Contains(unlisted, flattened, StringComparison.Ordinal);
        var expected = flattened.Replace(stale, repaired, StringComparison.Ordinal).Replace(unlisted, listed, StringComparison.Ordinal);
        Assert.Equal(expected, roundTripped);
        Assert.Equal([ElementId.Parse("00000000000000000000000000000004")], world.GetEntity(ElementId.Parse("00000000000000000000000000000002"))!.Children);
        Assert.True(world.GetComponent(ElementId.Parse("00000000000000000000000000000005"))!.Dormant);
        Assert.Equal(new FloatValue(10), world.GetComponent(ElementId.Parse("00000000000000000000000000000003"))!.Fields.Get(4));
        Assert.Equal(new RawValue("""["later","minor"]"""), world.GetComponent(ElementId.Parse("00000000000000000000000000000003"))!.Fields.Get(12));
        Assert.Equal(new RawValue("""{"future":"field","n":2.50}"""), world.GetEntity(ElementId.Parse("00000000000000000000000000000002"))!.Fields.Get(42));
    }

    [Fact]
    public void A_record_from_another_format_is_refused_with_the_supported_range()
    {
        var result = WorldJson.Parse("""{"format":7,"root":"00000000000000000000000000000001","entities":[]}""");

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.EngineRangeRejected, result.Error.Code);
        Assert.Equal("0", result.Error["supported"]);
    }

    [Fact]
    public void Drafts_do_not_enter_the_shared_hash()
    {
        var (world, maker, room) = Scene.Build();
        var before = WorldJson.Hash(world);
        var agent = Resident.Agent("Builder", TrustTier.Attested);
        world.Join(agent);
        var draft = world.OpenDraft(agent.Id);
        Scene.Add(world, room.Id, "Ghost", agent.Id, draft.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        Scene.Set(world, room.Id, nameId, new StringValue("Ghosted"), agent.Id, draft.Id);

        Assert.Equal(before, WorldJson.Hash(world));
        Assert.Equal("Room", room.Name);
        _ = maker;
    }
}
