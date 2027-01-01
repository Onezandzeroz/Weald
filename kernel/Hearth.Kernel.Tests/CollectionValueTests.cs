using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>The collection kinds the kernel holds: list, map, set, and the array and bag that declare how concurrent writes settle.</summary>
public class CollectionValueTests
{
    [Fact]
    public void Array_and_bag_types_parse_and_print_in_one_canonical_form()
    {
        Assert.Equal("array(int)", FieldType.ArrayOf(FieldType.Int).ToCanonicalString());
        Assert.Equal("bag(ref(resident))", FieldType.BagOf(FieldType.RefToResident()).ToCanonicalString());
        Assert.Equal(FieldType.ArrayOf(FieldType.ListOf(FieldType.Float)), FieldType.Parse("array(list(float))"));
        Assert.Equal(FieldType.BagOf(FieldType.String), FieldType.Parse(" bag( string )"));
        Assert.True(FieldType.Parse("array(int)").IsCollection);
        Assert.True(FieldType.Parse("map(string, int)").IsCollection);
        Assert.False(FieldType.Int.IsCollection);

        Assert.False(FieldType.TryParse("array()", out _, out var error));
        Assert.Contains("type name", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void An_array_and_a_bag_travel_through_the_tagged_and_typed_forms()
    {
        var array = new ArrayValue([new IntValue(1), new IntValue(2)]);
        // Without a type every item travels tagged, as a list's do.
        var tagged = array.ToJson();
        Assert.Equal("{\"kind\":\"array\",\"value\":[{\"kind\":\"int\",\"value\":1},{\"kind\":\"int\",\"value\":2}]}", tagged);
        Assert.Equal(array, ValueJson.Parse(tagged, null).Value);
        Assert.Equal("[1,2]", ValueJson.Serialize(array, FieldType.ArrayOf(FieldType.Int)));
        Assert.Equal(array, ValueJson.Parse("[1, 2]", FieldType.ArrayOf(FieldType.Int)).Value);

        var bag = new BagValue([new("b", new StringValue("late")), new("a", new StringValue("early"))]);
        Assert.Equal("{\"kind\":\"bag\",\"value\":{\"a\":{\"kind\":\"string\",\"value\":\"early\"},\"b\":{\"kind\":\"string\",\"value\":\"late\"}}}", bag.ToJson());
        Assert.Equal(bag, ValueJson.Parse(bag.ToJson(), null).Value);
        Assert.Equal(bag, ValueJson.Parse("{\"b\":\"late\",\"a\":\"early\"}", FieldType.BagOf(FieldType.String)).Value);
        Assert.Equal(["a", "b"], bag.Entries.Select(static e => e.Key).ToArray());
        Assert.Throws<ArgumentException>(() => new BagValue([new("a", new IntValue(1)), new("a", new IntValue(2))]));

        // A list is still a list: the same items in another kind are another value.
        Assert.NotEqual(array, (Value)new ListValue([new IntValue(1), new IntValue(2)]));
        Assert.Equal(FieldKind.Array, ValueChecks.TypeOf(array).Kind);
        Assert.Equal(FieldKind.Bag, ValueChecks.TypeOf(bag).Kind);
    }

    [Fact]
    public void An_array_and_a_bag_validate_item_by_item_with_the_path_of_the_first_fault()
    {
        var ints = FieldType.ArrayOf(FieldType.Int);
        var ok = ValueChecks.Validate(ints, new ArrayValue([new IntValue(1), new IntValue(2)]), "Scores");
        Assert.True(ok.IsOk, ok.ToString());

        var wrong = ValueChecks.Validate(ints, new ArrayValue([new IntValue(1), new StringValue("two")]), "Scores");
        Assert.True(wrong.IsError);
        Assert.Equal("Scores[1]", wrong.Error!.Path);

        var bag = ValueChecks.Validate(FieldType.BagOf(FieldType.Float), new BagValue([new("x", new FloatValue(1)), new("y", new IntValue(2))]), "Prices");
        Assert.True(bag.IsError);
        Assert.Equal("Prices.y", bag.Error!.Path);

        var kind = ValueChecks.Validate(ints, new ListValue([]), "Scores");
        Assert.True(kind.IsError);
        Assert.Contains("array", kind.Error!.Message);

        Assert.Equal(ArrayValue.Empty, TypeCatalog.Zero(ints));
        Assert.Equal(BagValue.Empty, TypeCatalog.Zero(FieldType.BagOf(FieldType.Int)));
        var array = new ArrayValue([new IntValue(1), new IntValue(2)]);
        Assert.Equal(SlotKind.Array, Slot.Of(ArrayValue.Empty).Kind);
        Assert.Equal(SlotKind.Bag, Slot.Of(BagValue.Empty).Kind);
        Assert.True(Slot.Of(array).SameAs(Slot.Of(new ArrayValue([new IntValue(1), new IntValue(2)]))));
        Assert.False(Slot.Of(array).SameAs(Slot.Of(new ArrayValue([new IntValue(2), new IntValue(1)]))));
    }

    [Fact]
    public void An_array_and_a_bag_land_through_the_front_door_and_travel_in_the_world_record()
    {
        var world = World.Create();
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var holder = world.Commit(new AddEntity(world.Root, Name: "Scores"), maker.Id, LayerId.Session).Value.CreatedEntities[0];
        var schema = world.Schemas.Register(new Schema
        {
            Name = "hearth.test.Scores",
            Minor = 0,
            Major = 1,
            Fields =
            [
                new FieldDef { Id = 1, Name = "scores", Type = FieldType.ArrayOf(FieldType.Int) },
                new FieldDef { Id = 2, Name = "flags", Type = FieldType.BagOf(FieldType.Bool) },
            ],
        });
        Assert.True(schema.IsOk, schema.ToString());
        var component = world.Commit(new AddComponent(holder, "hearth.test.Scores", 1), maker.Id, LayerId.Session).Value.CreatedComponents[0];

        var set = world.Commit(ChangeSet.Of(
            new SetField(component, 1, new ArrayValue([new IntValue(3), new IntValue(4)])),
            new SetField(component, 2, new BagValue([new("7", new BoolValue(true))]))), maker.Id, LayerId.Session);
        Assert.True(set.IsOk, set.ToString());

        var fields = world.GetComponent(component)!.Fields;
        Assert.Equal(new ArrayValue([new IntValue(3), new IntValue(4)]), fields.Get(1));
        Assert.Equal(new BagValue([new("7", new BoolValue(true))]), fields.Get(2));

        // A record parsed into a world that does not know the schema keeps the fields as they arrived, so the hash holds.
        var again = WorldJson.Parse(WorldJson.Serialize(world)).Value;
        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(again));

        // A reference inside a bag must exist, as one inside a list must.
        var residents = world.Schemas.Register(new Schema
        {
            Name = "hearth.test.Party",
            Minor = 0,
            Major = 1,
            Fields = [new FieldDef { Id = 1, Name = "members", Type = FieldType.BagOf(FieldType.RefToEntity()) }],
        });
        var party = world.Commit(new AddComponent(holder, "hearth.test.Party", 1), maker.Id, LayerId.Session).Value.CreatedComponents[0];
        var dangling = world.Commit(new SetField(party, 1, new BagValue([new("1", new RefValue(ElementId.Parse("0000000000000000000000000000dead")))])), maker.Id, LayerId.Session);
        Assert.True(dangling.IsError);
        Assert.Equal(ErrorCode.NotFound, dangling.Error!.Code);
    }
}
