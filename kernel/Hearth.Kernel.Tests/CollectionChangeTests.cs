using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>Item changes to a collection through the front door: how concurrent writers settle, and the budget a field declares.</summary>
public class CollectionChangeTests
{
    private const int Items = 1;

    private const int Locks = 2;

    private const int Prices = 3;

    private const int Loot = 4;

    private const int Free = 5;

    /// <summary>A component with a list budgeted at four items, an array, a dictionary, a bag budgeted at 40 bytes, and a free list.</summary>
    private static (World World, Resident Maker, ElementId Tray) Rig()
    {
        var world = World.Create();
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var registered = world.Schemas.Register(new Schema
        {
            Name = "hearth.test.Tray",
            Major = 1,
            Minor = 0,
            Fields =
            [
                new FieldDef { Id = Items, Name = "items", Type = FieldType.ListOf(FieldType.Int), MaxElements = 4 },
                new FieldDef { Id = Locks, Name = "locks", Type = FieldType.ArrayOf(FieldType.Int) },
                new FieldDef { Id = Prices, Name = "prices", Type = FieldType.MapOf(FieldType.String, FieldType.Float) },
                new FieldDef { Id = Loot, Name = "loot", Type = FieldType.BagOf(FieldType.String), MaxBytes = 40 },
                new FieldDef { Id = Free, Name = "free", Type = FieldType.ListOf(FieldType.Int) },
            ],
        });
        Assert.True(registered.IsOk, registered.ToString());
        var holder = world.Commit(new AddEntity(world.Root, Name: "Bench"), maker.Id, LayerId.Session).Value.CreatedEntities[0];
        var tray = world.Commit(new AddComponent(holder, "hearth.test.Tray", 1), maker.Id, LayerId.Session).Value.CreatedComponents[0];
        return (world, maker, tray);
    }

    private static Result<CommitReceipt> Commit(World world, Resident maker, params Change[] changes) =>
        world.Commit(ChangeSet.Of(changes), maker.Id, LayerId.Session);

    private static Value? Get(World world, ElementId tray, int field) => world.GetComponent(tray)!.Fields.Get(field);

    private static ListValue List(params long[] items) => new(items.Select(static i => (Value)new IntValue(i)).ToArray());

    [Fact]
    public void Two_adds_in_one_change_set_both_land_in_order()
    {
        var (world, maker, tray) = Rig();
        world.Commit(new SetField(tray, Items, List(1, 2)), maker.Id, LayerId.Session);

        var both = Commit(world, maker, new AppendItem(tray, Items, new IntValue(3)), new AppendItem(tray, Items, new IntValue(4)));
        Assert.True(both.IsOk, both.ToString());
        Assert.Equal(List(1, 2, 3, 4), Get(world, tray, Items));

        // Two change sets in one tick settle the same way: the second starts from what the first left.
        Commit(world, maker, new AppendItem(tray, Free, new IntValue(1)));
        Commit(world, maker, new AppendItem(tray, Free, new IntValue(2)));
        Commit(world, maker, new InsertItem(tray, Free, 0, new IntValue(9)));
        Commit(world, maker, new SetItemAt(tray, Free, 1, new IntValue(8)));
        Commit(world, maker, new RemoveItemAt(tray, Free, 0));
        Assert.Equal(List(8, 2), Get(world, tray, Free));
    }

    [Fact]
    public void An_array_merges_as_a_whole_and_takes_no_add()
    {
        var (world, maker, tray) = Rig();
        world.Commit(new SetField(tray, Locks, new ArrayValue([new IntValue(1), new IntValue(2)])), maker.Id, LayerId.Session);

        var added = Commit(world, maker, new AppendItem(tray, Locks, new IntValue(3)));
        Assert.True(added.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, added.Error!.Code);
        Assert.Contains("merges as a whole", added.Error.Message);

        var replaced = Commit(world, maker, new SetItemAt(tray, Locks, 1, new IntValue(9)));
        Assert.True(replaced.IsOk, replaced.ToString());
        Assert.Equal(new ArrayValue([new IntValue(1), new IntValue(9)]), Get(world, tray, Locks));
    }

    [Fact]
    public void A_dictionary_settles_each_key_by_its_last_editor()
    {
        var (world, maker, tray) = Rig();
        Commit(world, maker, new SetKey(tray, Prices, "bolt", new FloatValue(1)), new SetKey(tray, Prices, "nut", new FloatValue(2)));
        Assert.Equal(new MapValue([new("bolt", new FloatValue(1)), new("nut", new FloatValue(2))]), Get(world, tray, Prices));

        Commit(world, maker, new SetKey(tray, Prices, "bolt", new FloatValue(3)));
        Assert.Equal(new FloatValue(3), ((MapValue)Get(world, tray, Prices)!).Entries[0].Value);

        // A removal then a write in one set leaves the key; a write then a removal takes it.
        Commit(world, maker, new RemoveKey(tray, Prices, "nut"), new SetKey(tray, Prices, "nut", new FloatValue(5)));
        Assert.Equal(new FloatValue(5), ((MapValue)Get(world, tray, Prices)!).Entries[1].Value);
        Commit(world, maker, new SetKey(tray, Prices, "nut", new FloatValue(6)), new RemoveKey(tray, Prices, "nut"));
        Assert.Single(((MapValue)Get(world, tray, Prices)!).Entries);

        // Removing a key that is gone is no change, so two writers may remove one key.
        var gone = Commit(world, maker, new RemoveKey(tray, Prices, "nut"));
        Assert.True(gone.IsOk, gone.ToString());
        Assert.Equal(0, gone.Value.Changes);
    }

    [Fact]
    public void A_bag_keeps_equal_items_under_their_own_ids()
    {
        var (world, maker, tray) = Rig();
        var both = Commit(world, maker, new SetKey(tray, Loot, "x", new StringValue("sword")), new SetKey(tray, Loot, "y", new StringValue("sword")));
        Assert.True(both.IsOk, both.ToString());
        Assert.Equal(2, ((BagValue)Get(world, tray, Loot)!).Entries.Count);

        var wrong = Commit(world, maker, new SetKey(tray, Loot, "z", new IntValue(1)));
        Assert.True(wrong.IsError);
        Assert.Equal("loot.z", wrong.Error!.Path);

        var empty = Commit(world, maker, new SetKey(tray, Loot, "", new StringValue("sword")));
        Assert.True(empty.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, empty.Error!.Code);
    }

    [Fact]
    public void An_index_outside_the_list_is_a_typed_error_and_lands_nothing()
    {
        var (world, maker, tray) = Rig();
        world.Commit(new SetField(tray, Items, List(1, 2)), maker.Id, LayerId.Session);

        var outside = Commit(world, maker, new AppendItem(tray, Items, new IntValue(3)), new InsertItem(tray, Items, 9, new IntValue(4)));
        Assert.True(outside.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, outside.Error!.Code);
        Assert.Equal("9", outside.Error["index"]);
        Assert.Equal("3", outside.Error["count"]);
        Assert.Equal(List(1, 2), Get(world, tray, Items));

        var wrongKind = Commit(world, maker, new AppendItem(tray, Prices, new FloatValue(1)));
        Assert.True(wrongKind.IsError);
        Assert.Equal("a list", wrongKind.Error!["expected"]);
    }

    [Fact]
    public void A_budget_is_checked_on_what_the_changes_leave()
    {
        var (world, maker, tray) = Rig();
        world.Commit(new SetField(tray, Items, List(1, 2)), maker.Id, LayerId.Session);

        var over = Commit(world, maker, new AppendItem(tray, Items, new IntValue(3)), new AppendItem(tray, Items, new IntValue(4)), new AppendItem(tray, Items, new IntValue(5)));
        Assert.True(over.IsError);
        Assert.Equal(ErrorCode.BudgetExceeded, over.Error!.Code);
        Assert.Equal("4", over.Error["budget"]);
        Assert.Equal("5", over.Error["actual"]);
        Assert.Equal("elements", over.Error["unit"]);
        Assert.Equal(List(1, 2), Get(world, tray, Items));

        var whole = world.Commit(new SetField(tray, Items, List(1, 2, 3, 4, 5)), maker.Id, LayerId.Session);
        Assert.True(whole.IsError, whole.ToString());
        Assert.Equal(ErrorCode.BudgetExceeded, whole.Error!.Code);

        var within = Commit(world, maker, new AppendItem(tray, Items, new IntValue(3)), new AppendItem(tray, Items, new IntValue(4)));
        Assert.True(within.IsOk, within.ToString());

        // A field with no declaration has no budget.
        var free = world.Commit(new SetField(tray, Free, List(Enumerable.Range(0, 5_000).Select(static i => (long)i).ToArray())), maker.Id, LayerId.Session);
        Assert.True(free.IsOk, free.ToString());

        var bytes = Commit(world, maker, new SetKey(tray, Loot, "a", new StringValue(new string('x', 50))));
        Assert.True(bytes.IsError);
        Assert.Equal(ErrorCode.BudgetExceeded, bytes.Error!.Code);
        Assert.Equal("bytes", bytes.Error["unit"]);
        var fits = Commit(world, maker, new SetKey(tray, Loot, "a", new StringValue(new string('x', 20))));
        Assert.True(fits.IsOk, fits.ToString());
    }

    [Fact]
    public void An_item_change_is_chronicled_as_the_whole_value_before_and_after()
    {
        var (world, maker, tray) = Rig();
        world.Commit(new SetField(tray, Items, List(1, 2)), maker.Id, LayerId.Session);
        var before = world.Chronicle.LastSequence;

        Commit(world, maker, new AppendItem(tray, Items, new IntValue(3)));

        var change = world.Chronicle.Since(before).Single(static e => e.Kind == OpKind.SetField);
        Assert.Equal(List(1, 2), change.Before);
        Assert.Equal(List(1, 2, 3), change.After);
        Assert.Equal(maker.Id, change.Actor);
    }

    [Fact]
    public void Budgets_travel_in_the_schema_json_and_belong_on_collections()
    {
        var (world, _, tray) = Rig();
        var schema = world.Schemas.Latest("hearth.test.Tray", 1)!;
        var again = SchemaJson.Parse(SchemaJson.Serialize(schema));
        Assert.True(again.IsOk, again.ToString());
        Assert.Equal(4, again.Value.Field("items")!.MaxElements);
        Assert.Equal(40, again.Value.Field("loot")!.MaxBytes);
        Assert.Null(again.Value.Field("locks")!.MaxElements);
        Assert.Equal(schema.Fingerprint, again.Value.Fingerprint);

        var scalar = world.Schemas.Register(new Schema
        {
            Name = "hearth.test.Scalar",
            Major = 1,
            Minor = 0,
            Fields = [new FieldDef { Id = 1, Name = "count", Type = FieldType.Int, MaxElements = 3 }],
        });
        Assert.True(scalar.IsError);
        Assert.Contains("maxElements belongs on a collection", scalar.Error!.Message);

        var defaultOver = world.Schemas.Register(new Schema
        {
            Name = "hearth.test.Default",
            Major = 1,
            Minor = 0,
            Fields = [new FieldDef { Id = 1, Name = "items", Type = FieldType.ListOf(FieldType.Int), MaxElements = 2, Default = List(1, 2, 3) }],
        });
        Assert.True(defaultOver.IsError);
        Assert.Equal(ErrorCode.BudgetExceeded, defaultOver.Error!.Code);
        Assert.EndsWith("/default", defaultOver.Error.Path);

        Assert.Equal(3, ValueChecks.SizeOf(new StringValue("abc")));
        Assert.Equal(24, ValueChecks.SizeOf(List(1, 2)));
        Assert.Equal(8 + 1 + 8 + 8, ValueChecks.SizeOf(new BagValue([new("a", new IntValue(1))])));
        Assert.Equal(2, ValueChecks.Count(List(1, 2)));
        Assert.Null(ValueChecks.Count(new IntValue(1)));
    }
}
