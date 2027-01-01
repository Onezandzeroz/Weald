using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>Context values: what an entity provides to what hangs under it, through the front door.</summary>
public class ContextValueTests
{
    private static (World World, Resident Maker, Entity Body, Entity Jacket) Rig()
    {
        var world = World.Create();
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var body = world.Commit(new AddEntity(world.Root, Name: "Body"), maker.Id, LayerId.Session).Value.CreatedEntities[0];
        var jacket = world.Commit(new AddEntity(body, Name: "Jacket"), maker.Id, LayerId.Session).Value.CreatedEntities[0];
        return (world, maker, world.GetEntity(body)!, world.GetEntity(jacket)!);
    }

    private static Value? Context(World world, Entity entity, string name) =>
        world.ContextOf(entity.Id).Where(pair => pair.Key == name).Select(pair => (Value?)ValueJson.Parse(pair.Value.Json, null).Value).FirstOrDefault();

    [Fact]
    public void A_provided_value_lands_on_the_entity_in_its_tagged_form_and_reads_back_typed()
    {
        var (world, maker, body, _) = Rig();

        var provided = world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(0.16, 0.30, 0.41, 1)), maker.Id, LayerId.Session);

        Assert.True(provided.IsOk, provided.ToString());
        Assert.Equal(new ColorValue(0.16, 0.30, 0.41, 1), Context(world, body, "outfit.accent"));
        var raw = Assert.Single(world.ContextOf(body.Id));
        Assert.Equal("outfit.accent", raw.Key);
        Assert.Contains("\"kind\":\"color\"", raw.Value.Json);
    }

    [Fact]
    public void Two_provides_in_one_change_set_both_land()
    {
        var (world, maker, body, _) = Rig();

        var both = world.Commit(ChangeSet.Of(
            new ProvideContext(body.Id, "outfit.accent", new ColorValue(1, 0, 0, 1)),
            new ProvideContext(body.Id, "world.rules.maxSpeed", new FloatValue(3.5))), maker.Id, LayerId.Session);

        Assert.True(both.IsOk, both.ToString());
        Assert.Equal(2, world.ContextOf(body.Id).Count);
        Assert.Equal(new ColorValue(1, 0, 0, 1), Context(world, body, "outfit.accent"));
        Assert.Equal(new FloatValue(3.5), Context(world, body, "world.rules.maxSpeed"));
    }

    [Fact]
    public void Providing_again_under_a_name_replaces_it_and_dropping_removes_it()
    {
        var (world, maker, body, _) = Rig();

        world.Commit(new ProvideContext(body.Id, "mood", new StringValue("calm")), maker.Id, LayerId.Session);
        world.Commit(new ProvideContext(body.Id, "mood", new StringValue("bright")), maker.Id, LayerId.Session);
        Assert.Equal(new StringValue("bright"), Context(world, body, "mood"));

        world.Commit(new DropContext(body.Id, "mood"), maker.Id, LayerId.Session);
        Assert.Empty(world.ContextOf(body.Id));
    }

    [Fact]
    public void The_nearest_ancestor_that_provides_a_name_is_the_provider_and_a_closed_scope_ends_the_walk()
    {
        var (world, maker, body, jacket) = Rig();
        world.Commit(new ProvideContext(world.Root, "theme", new StringValue("night")), maker.Id, LayerId.Session);
        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(0, 1, 0, 1)), maker.Id, LayerId.Session);

        Assert.Equal(body.Id, world.ContextProvider(jacket.Id, "outfit.accent"));
        Assert.Equal(world.Root, world.ContextProvider(jacket.Id, "theme"));
        Assert.Equal(ElementId.Empty, world.ContextProvider(jacket.Id, "nothing.provides.this"));

        // The same name on the nearer ancestor wins.
        world.Commit(new ProvideContext(body.Id, "theme", new StringValue("day")), maker.Id, LayerId.Session);
        Assert.Equal(body.Id, world.ContextProvider(jacket.Id, "theme"));

        // A closed body keeps its own values and hides what is above it.
        var closed = world.Commit(new SetField(body.Id, EntitySchema.ContextClosedField, new BoolValue(true)), maker.Id, LayerId.Session);
        Assert.True(closed.IsOk, closed.ToString());
        Assert.Equal(body.Id, world.ContextProvider(jacket.Id, "theme"));
        world.Commit(new DropContext(body.Id, "theme"), maker.Id, LayerId.Session);
        Assert.Equal(ElementId.Empty, world.ContextProvider(jacket.Id, "theme"));

        // The closed entity is the boundary: a use on it inherits nothing either, while a sibling outside still does.
        Assert.Equal(ElementId.Empty, world.ContextProvider(body.Id, "theme"));
        var hat = world.Commit(new AddEntity(world.Root, Name: "Hat"), maker.Id, LayerId.Session).Value.CreatedEntities[0];
        Assert.Equal(world.Root, world.ContextProvider(hat, "theme"));
    }

    [Fact]
    public void A_provide_is_chronicled_as_the_whole_map_before_and_after()
    {
        var (world, maker, body, _) = Rig();
        world.Commit(new ProvideContext(body.Id, "mood", new StringValue("calm")), maker.Id, LayerId.Session);
        var before = world.Chronicle.LastSequence;

        world.Commit(new ProvideContext(body.Id, "light", new BoolValue(true)), maker.Id, LayerId.Session);

        var change = world.Chronicle.Since(before).Single(static e => e.Kind == OpKind.SetField && e.FieldId == EntitySchema.ContextField);
        Assert.Single(((MapValue)change.Before!).Entries);
        Assert.Equal(2, ((MapValue)change.After!).Entries.Count);
    }

    [Fact]
    public void A_provide_is_refused_for_a_name_that_is_not_dotted_lower_camel_and_for_raw_data()
    {
        var (world, maker, body, _) = Rig();

        var named = world.Commit(new ProvideContext(body.Id, "Outfit Accent", new BoolValue(true)), maker.Id, LayerId.Session);
        Assert.True(named.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, named.Error!.Code);

        var raw = world.Commit(new ProvideContext(body.Id, "mood", new RawValue("{}")), maker.Id, LayerId.Session);
        Assert.True(raw.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, raw.Error!.Code);
        Assert.Empty(world.ContextOf(body.Id));
    }

    [Fact]
    public void Context_values_travel_in_the_world_record_and_come_back_typed()
    {
        var (world, maker, body, jacket) = Rig();
        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(0.16, 0.30, 0.41, 1)), maker.Id, LayerId.Session);
        world.Commit(new SetField(jacket.Id, EntitySchema.ContextClosedField, new BoolValue(true)), maker.Id, LayerId.Session);

        var text = WorldJson.Serialize(world);
        var again = WorldJson.Parse(text).Value;

        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(again));
        Assert.Equal(new ColorValue(0.16, 0.30, 0.41, 1), Context(again, again.GetEntity(body.Id)!, "outfit.accent"));
        Assert.True(again.GetEntity(jacket.Id)!.Fields.Get<BoolValue>(EntitySchema.ContextClosedField)!.Item);
    }

    [Fact]
    public void A_record_from_before_the_minor_loads_with_no_context_and_hashes_as_it_did()
    {
        var record = File.ReadAllText(Path.Combine(TestRepo.Root, "corpus", "worlds", "first-light", "world.body.json"));
        var world = WorldJson.Parse(record).Value;
        var expected = File.ReadAllText(Path.Combine(TestRepo.Root, "corpus", "worlds", "first-light", "world.sha256")).Trim();

        Assert.Equal(ElementId.Empty, world.ContextProvider(world.Root, "anything"));
        Assert.Equal(expected, WorldJson.DocumentHash(world).ToString());
    }
}
