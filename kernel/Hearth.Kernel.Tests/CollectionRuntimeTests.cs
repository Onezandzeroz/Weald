using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Xunit;
using static Hearth.Kernel.Tests.EmberRig;

namespace Hearth.Kernel.Tests;

/// <summary>
/// Collections in a running Ember: a body's write lands as item changes beside another writer's in the same tick,
/// a bag mints an id per item, foreach walks each kind, and a budget stops a write before it lands.
/// </summary>
public class CollectionRuntimeTests
{
    private static ListValue Ints(params long[] items) => new(items.Select(static item => (Value)new IntValue(item)).ToArray());

    private static long[] IntItems(Value? value) => Assert.IsType<ListValue>(value).Items.Select(static item => Assert.IsType<IntValue>(item).Item).ToArray();

    // ------------------------------------------------------------------ merges

    [Fact]
    public void A_bodys_add_to_a_list_lands_as_an_item_change_beside_another_writers_add_in_the_same_tick()
    {
        var rig = RigFor("""
            pack hearth.trays

            ember Tray {
              state items: List(Int) = [1, 2]
              event receive(number: Int)
              on receive(number) -> items := add(items, number)
            }
            """);
        Ticks(rig, 1);
        var items = rig.Instance.Program.FieldIds["items"];

        // Another writer's change lands in the same intake as the body's write, after the body read the field.
        var once = false;
        rig.Loop.AfterIntake += () =>
        {
            if (once)
            {
                return;
            }

            once = true;
            rig.Loop.Post(new AppendItem(rig.Instance.Component, items, new IntValue(100)), rig.Actor.Id, LayerId.Session);
        };
        rig.Runtime.Raise(rig.Instance.Component, "receive", [Slot.Of(3L)]);
        rig.Loop.Step();

        Assert.Equal([1, 2, 100, 3], IntItems(Field(rig, "items")));
        Assert.Equal(string.Empty, Status(rig));
    }

    [Fact]
    public void An_array_is_written_whole_so_the_last_writer_in_a_tick_wins()
    {
        var rig = RigFor("""
            pack hearth.trays

            ember Tray {
              state locks: Array(Int) = [1, 2]
              event turn(number: Int)
              on turn(number) -> locks := add(locks, number)
            }
            """);
        Ticks(rig, 1);

        // The other writer's value lands in the same intake; the body's whole value replaces it.
        var once = false;
        rig.Loop.AfterIntake += () =>
        {
            if (once)
            {
                return;
            }

            once = true;
            rig.Loop.Post(new SetField(rig.Instance.Component, rig.Instance.Program.FieldIds["locks"], new ArrayValue(Ints(1, 2, 100).Items)), rig.Actor.Id, LayerId.Session);
        };
        rig.Runtime.Raise(rig.Instance.Component, "turn", [Slot.Of(3L)]);
        rig.Loop.Step();

        var locks = Assert.IsType<ArrayValue>(Field(rig, "locks"));
        Assert.Equal([1, 2, 3], locks.Items.Select(static item => Assert.IsType<IntValue>(item).Item).ToArray());
    }

    [Fact]
    public void A_computed_output_is_the_derived_value_whatever_else_landed_in_its_field()
    {
        var rig = RigFor("""
            pack hearth.trays

            ember Tray {
              state items: List(Int) = [1, 2]
              output mirror: List(Int) = items
              event receive(number: Int)
              on receive(number) -> items := add(items, number)
            }
            """);
        Ticks(rig, 2);
        Assert.Equal([1, 2], IntItems(Field(rig, "mirror")));

        var once = false;
        rig.Loop.AfterIntake += () =>
        {
            if (once)
            {
                return;
            }

            once = true;
            rig.Loop.Post(new AppendItem(rig.Instance.Component, rig.Instance.Program.FieldIds["mirror"], new IntValue(100)), rig.Actor.Id, LayerId.Session);
        };
        rig.Runtime.Raise(rig.Instance.Component, "receive", [Slot.Of(3L)]);
        rig.Loop.Step();

        // An output derives its whole value from what it reads: the node reads the state after the handler's
        // write lands, and the other writer's item gives way to the derived value.
        Assert.Equal([1, 2, 3], IntItems(Field(rig, "mirror")));
        Assert.Equal([1, 2, 3], IntItems(Field(rig, "items")));
    }

    // ------------------------------------------------------------------ bags and foreach

    [Fact]
    public void A_bag_mints_a_different_id_for_each_item_even_when_the_items_are_equal()
    {
        var rig = RigFor("""
            pack hearth.purses

            ember Purse {
              state loot: Bag(String)
              event grab(what: String)
              on grab(what) -> loot := add(loot, what)
            }
            """);
        Ticks(rig, 1);
        Raise(rig, "grab", Slot.Of("coin"));
        Raise(rig, "grab", Slot.Of("coin"));

        var loot = Assert.IsType<BagValue>(Field(rig, "loot"));
        Assert.Equal(["coin", "coin"], loot.Entries.Select(static pair => Assert.IsType<StringValue>(pair.Value).Item).ToArray());
        var component = rig.Instance.Component.ToShortString();
        Assert.Equal([$"{component}#0", $"{component}#1"], loot.Entries.Select(static pair => pair.Key).ToArray());
    }

    [Fact]
    public void A_foreach_steps_over_a_list_and_skips_and_stops_as_told()
    {
        var rig = RigFor("""
            pack hearth.tallies

            ember Tally {
              state sum: Int = 0
              event over(xs: List(Int))
              on over(xs) -> {
                sum := 0
                foreach x in xs {
                  if x == 2 then continue
                  if x == 5 then break
                  sum := sum + x
                }
              }
            }
            """);
        Raise(rig, "over", Slot.Of(Ints(1, 2, 3, 4, 5, 6)));

        Assert.Equal(new IntValue(8), Field(rig, "sum"));
    }

    [Fact]
    public void A_foreach_over_a_dictionary_walks_its_keys_in_order()
    {
        var rig = RigFor("""
            pack hearth.shops

            ember Shop {
              state prices: Dictionary(String, Int) = {"bolt": 3, "nut": 5}
              state total: Int = 0
              event addUp
              on addUp -> {
                total := 0
                foreach key in prices {
                  total := total + getKey(prices, key)
                }
              }
            }
            """);
        Ticks(rig, 1);
        Raise(rig, "addUp");

        Assert.Equal(new IntValue(8), Field(rig, "total"));
    }

    [Fact]
    public void A_pick_outside_the_collection_is_a_typed_error_on_the_status()
    {
        var rig = RigFor("""
            pack hearth.trays

            ember Tray {
              state items: List(Int) = [1, 2]
              state picked: Int = 0
              event receive(number: Int)
              on receive(number) -> picked := pick(items, number)
            }
            """);
        Ticks(rig, 1);
        Raise(rig, "receive", Slot.Of(5L));

        Assert.Equal("Index 5 is outside a collection of 2.", Status(rig));
        Assert.Equal(new IntValue(0), Field(rig, "picked"));
    }

    // ------------------------------------------------------------------ budgets

    [Fact]
    public void A_write_over_a_collections_budget_is_a_typed_error_and_the_collection_stands()
    {
        var rig = RigFor("""
            pack hearth.trays

            ember Tray {
              state items: List(Int) (max: 2) = []
              event receive(number: Int)
              on receive(number) -> items := add(items, number)
            }
            """);
        Ticks(rig, 1);
        Raise(rig, "receive", Slot.Of(1L));
        Raise(rig, "receive", Slot.Of(2L));
        Raise(rig, "receive", Slot.Of(3L));

        Assert.Equal([1, 2], IntItems(Field(rig, "items")));
        Assert.Equal("A write holds 3 item(s), over this collection's budget of 2.", Status(rig));
        Assert.StartsWith("[BudgetExceeded] A write holds 3 item(s), over this collection's budget of 2.", Assert.Single(Notices(rig)));
    }

    [Fact]
    public void A_declared_budget_is_on_the_schema_field_and_an_undeclared_one_takes_the_defaults()
    {
        var rig = RigFor("""
            pack hearth.trays

            ember Tray {
              state items: List(Int) (max: 64) = []
              state prices: Dictionary(String, Float) (max: 16, bytes: 1024) = {}
              state plain: List(Int) = []
              state scalar: Int = 0
            }
            """);
        var schema = rig.World.SchemaOf(rig.Instance.Component)!;

        // A declared count leaves the byte budget at its default.
        var items = schema.Field("items")!;
        Assert.Equal(64, items.MaxElements);
        Assert.Equal(65536, items.MaxBytes);

        var prices = schema.Field("prices")!;
        Assert.Equal(16, prices.MaxElements);
        Assert.Equal(1024, prices.MaxBytes);

        var plain = schema.Field("plain")!;
        Assert.Equal(1024, plain.MaxElements);
        Assert.Equal(65536, plain.MaxBytes);

        var scalar = schema.Field("scalar")!;
        Assert.Null(scalar.MaxElements);
        Assert.Null(scalar.MaxBytes);
    }

    // ------------------------------------------------------------------ the checker

    [Fact]
    public void The_checker_refuses_what_the_collections_do_not_allow()
    {
        const string pack = "pack hearth.checks\n\nember Probe {\n  ";
        (string Body, string Message)[] cases =
        [
            ("state items: List(Int) = [1, \"two\"]", "String where a Int is needed."),
            ("state n: Int = 0\n  event go\n  on go -> { var mixed := [1, \"two\"]\n    n := count(mixed) }", "The items of a list literal are of one type, and these are a Int and a String."),
            ("state n: Int = 0\n  event go\n  on go -> { var empty := []\n    n := count(empty) }", "An empty list literal is written where a list or an array is declared"),
            ("state n: Int = 0\n  event go\n  on go -> { var nothing := {}\n    n := count(nothing) }", "An empty dictionary literal is written where a dictionary is declared"),
            ("state b: Bag(Int) = []", "A bag has no literal"),
            ("state n: Int (max: 4) = 0", "a budget belongs on a collection"),
            ("state prices: Dictionary(String, Int) = {\"a\": 1, \"a\": 2}", "A dictionary literal keys each value once."),
            ("state prices: Dictionary(String, Int) = {\"a\": 1}\n  event go\n  on go -> prices := add(prices, 1)", "`add` takes a list, an array, a set or a bag; a dictionary takes setKey"),
            ("state prices: Dictionary(String, Int) = {\"a\": 1}\n  event go\n  on go -> prices := setAt(prices, 0, 1)", "`setAt` takes a list or an array"),
            ("state xs: List(Int) = [1]\n  event go\n  on go -> xs := getKey(xs, \"a\")", "`getKey` takes a dictionary or a bag"),
            ("state n: Int = 0\n  event go\n  on go -> n := pick(n, 0)", "`pick` takes a collection"),
            ("state n: Int = 0\n  event go\n  on go -> { foreach x in n { n := x } }", "A foreach reads a collection with an element type"),
            ("fun f(xs: Nope(Int)) -> Int {\n    return 0\n  }\n  state n: Int = f([1])", "A function parameter is a name, or `name: Type`"),
        ];

        foreach (var (body, message) in cases)
        {
            var compiled = EmberCompiler.Compile(pack + body + "\n}");
            Assert.True(compiled.IsError, message);
            Assert.Equal(ErrorCode.ValidationFailed, compiled.Error.Code);
            Assert.True(compiled.Error.Message.Contains(message, StringComparison.Ordinal), $"{message}\n  got: {compiled.Error.Message}");
        }
    }

    [Fact]
    public void A_typed_parameter_and_an_int_item_in_a_float_list_are_accepted()
    {
        var rig = RigFor("""
            pack hearth.tallies

            ember Tally {
              state xs: List(Float) = [1, 2.5]
              state total: Float = 0.0
              event over
              on over -> total := tally(xs)

              fun tally(xs: List(Float)) -> Float {
                var sum: Float = 0.0
                foreach x in xs {
                  sum := sum + x
                }
                return sum
              }
            }
            """);
        Ticks(rig, 1);
        Raise(rig, "over");

        Assert.Equal(new FloatValue(3.5), Field(rig, "total"));
        Assert.Equal(FieldType.ListOf(FieldType.Float), rig.Program.Variables.Single(static v => v.Name == "xs").Type);
    }
}
