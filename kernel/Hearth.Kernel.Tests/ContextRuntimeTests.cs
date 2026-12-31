using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>Context values as an Ember reads them: a use binds as one graph edge, settles when the world moves, and never reads a value that is not there.</summary>
public class ContextRuntimeTests
{
    private const string Trim = """
        pack hearth.outfits

        ember Trim {
          signal accent: Color = use outfit.accent
          output shown: Color = use outfit.accent
        }
        """;

    /// <summary>A world with a body under the root and a jacket under the body.</summary>
    private static (World World, Resident Maker, Entity Body, Entity Jacket) Tree()
    {
        var world = World.Create();
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var body = Scene.Add(world, world.Root, "Body", maker.Id);
        var jacket = Scene.Add(world, body.Id, "Jacket", maker.Id);
        return (world, maker, world.GetEntity(body.Id)!, world.GetEntity(jacket.Id)!);
    }

    private static (TickLoop Loop, EmberRuntime Runtime, EmberInstance Instance) Attach(World world, Entity entity, Resident maker, string source)
    {
        var compiled = EmberCompiler.Compile(source);
        Assert.True(compiled.IsOk, compiled.IsError ? compiled.Error.ToString() : "ok");
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var attached = runtime.Attach(compiled.Value, entity.Id, maker.Id);
        Assert.True(attached.IsOk, attached.IsError ? attached.Error.ToString() : "ok");
        return (loop, runtime, attached.Value);
    }

    private static void Ticks(TickLoop loop, int count)
    {
        foreach (var _ in loop.Run(count))
        {
        }
    }

    private static ColorValue Accent(EmberInstance instance) => (ColorValue)instance.SignalValue("accent")!;

    private static string Status(World world, EmberInstance instance) => ((StringValue)world.GetComponent(instance.Component)!.Fields.Get(instance.Program.Status.FieldId)!).Item;

    [Fact]
    public void A_use_reads_the_nearest_ancestor_that_provides_the_name()
    {
        var (world, maker, body, jacket) = Tree();
        world.Commit(new ProvideContext(world.Root, "outfit.accent", new ColorValue(0, 0, 1, 1)), maker.Id, LayerId.Session);
        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(1, 0, 0, 1)), maker.Id, LayerId.Session);

        var (loop, _, instance) = Attach(world, jacket, maker, Trim);
        Ticks(loop, 1);

        Assert.Equal(new ColorValue(1, 0, 0, 1), Accent(instance));
        Assert.Equal(new ColorValue(1, 0, 0, 1), world.GetComponent(instance.Component)!.Fields.Get(instance.Program.FieldIds["shown"]));
        Assert.Empty(instance.Dormant);
        Assert.Equal(FieldType.Color, Assert.Single(instance.Program.Uses).Type);
    }

    [Fact]
    public void A_change_in_the_provider_wakes_the_reader_once_and_nothing_else_does()
    {
        var (world, maker, body, jacket) = Tree();
        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(1, 0, 0, 1)), maker.Id, LayerId.Session);
        var (loop, _, instance) = Attach(world, jacket, maker, Trim);
        Ticks(loop, 1);

        var signal = instance.Signal("accent")!;
        var evaluations = signal.Evaluations;

        // An idle tick costs nothing, and a change elsewhere in the world costs nothing.
        Ticks(loop, 5);
        world.Commit(new SetField(body.Id, 4, new StringValue("Torso")), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Equal(evaluations, signal.Evaluations);

        // A new value under the same name is one evaluation.
        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(0, 1, 0, 1)), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Equal(evaluations + 1, signal.Evaluations);
        Assert.Equal(new ColorValue(0, 1, 0, 1), Accent(instance));
    }

    [Fact]
    public void A_use_with_no_provider_is_a_dormant_dependency_that_binds_when_something_provides_it()
    {
        var (world, maker, body, jacket) = Tree();
        var (loop, _, instance) = Attach(world, jacket, maker, Trim);

        var missing = Assert.Single(instance.Dormant);
        Assert.Equal(ErrorCode.ContextMissing, missing.Code);
        Assert.Contains("\"outfit.accent\"", missing.Message);
        Assert.Equal("outfit.accent", missing["name"]);

        Ticks(loop, 1);
        Assert.Equal(ErrorCode.ContextMissing, instance.Signal("accent")!.Status!.Code);
        Assert.Contains("outfit.accent", Status(world, instance));

        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(1, 0, 0, 1)), maker.Id, LayerId.Session);
        Ticks(loop, 1);

        Assert.Empty(instance.Dormant);
        Assert.Null(instance.Signal("accent")!.Status);
        Assert.Equal(new ColorValue(1, 0, 0, 1), Accent(instance));
        Assert.Contains(world.Chronicle.Since(0).Where(static e => e.Kind == OpKind.Notice), static e => e.Note!.Contains("provides it"));
    }

    [Fact]
    public void A_closed_scope_keeps_its_own_values_and_hides_what_is_above_it()
    {
        var (world, maker, body, jacket) = Tree();
        world.Commit(new ProvideContext(world.Root, "theme", new StringValue("night")), maker.Id, LayerId.Session);
        world.Commit(new ProvideContext(body.Id, "theme", new StringValue("day")), maker.Id, LayerId.Session);
        var (loop, _, instance) = Attach(world, jacket, maker, """
            pack hearth.mood

            ember Mood {
              signal theme: String = use theme
            }
            """);
        Ticks(loop, 1);
        Assert.Equal(new StringValue("day"), instance.SignalValue("theme"));

        // Closed keeps its own value, and withdrawing it leaves nothing to read: the closed body hides the root's.
        world.Commit(new SetField(body.Id, EntitySchema.ContextClosedField, new BoolValue(true)), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Equal(new StringValue("day"), instance.SignalValue("theme"));

        world.Commit(new DropContext(body.Id, "theme"), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Equal(ErrorCode.ContextMissing, Assert.Single(instance.Dormant).Code);

        // Open again, the root provides it.
        world.Commit(new SetField(body.Id, EntitySchema.ContextClosedField, new BoolValue(false)), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Empty(instance.Dormant);
        Assert.Equal(new StringValue("night"), instance.SignalValue("theme"));
    }

    [Fact]
    public void A_provider_that_gives_another_type_is_a_typed_error_until_it_gives_the_right_one()
    {
        var (world, maker, body, jacket) = Tree();
        world.Commit(new ProvideContext(body.Id, "outfit.accent", new FloatValue(0.5)), maker.Id, LayerId.Session);
        var (loop, _, instance) = Attach(world, jacket, maker, Trim);
        Ticks(loop, 1);

        var wrong = Assert.Single(instance.Dormant);
        Assert.Equal(ErrorCode.ValidationFailed, wrong.Code);
        Assert.Equal("Color", wrong["expected"]);
        Assert.Equal("Float", wrong["found"]);
        Assert.Contains("reads it as a Color", wrong.Message);

        world.Commit(new ProvideContext(body.Id, "outfit.accent", new ColorValue(0, 0, 0, 1)), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Empty(instance.Dormant);
        Assert.Equal(new ColorValue(0, 0, 0, 1), Accent(instance));
    }

    [Fact]
    public void An_int_provided_where_a_float_is_read_widens()
    {
        var (world, maker, body, jacket) = Tree();
        world.Commit(new ProvideContext(body.Id, "world.rules.maxSpeed", new IntValue(3)), maker.Id, LayerId.Session);
        var (loop, _, instance) = Attach(world, jacket, maker, """
            pack hearth.rules

            ember Speed {
              signal limit: Float = use world.rules.maxSpeed
            }
            """);
        Ticks(loop, 1);

        Assert.Empty(instance.Dormant);
        Assert.Equal(new FloatValue(3), instance.SignalValue("limit"));
    }

    [Fact]
    public void A_handler_that_reads_a_missing_use_fails_typed_and_can_recover()
    {
        var (world, maker, body, jacket) = Tree();
        var (loop, runtime, instance) = Attach(world, jacket, maker, """
            pack hearth.mood

            ember Mood {
              event go

              on go -> {
                try {
                  status := use mood
                } recover (e) {
                  status := "no mood: " + e.message
                }
              }
            }
            """);
        Ticks(loop, 1);
        runtime.Raise(instance.Component, "go", default);
        loop.Step();
        Assert.StartsWith("no mood: ", instance.StatusValue);
        Assert.Contains("\"mood\"", instance.StatusValue);

        world.Commit(new ProvideContext(body.Id, "mood", new StringValue("calm")), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        runtime.Raise(instance.Component, "go", default);
        loop.Step();
        Assert.Equal("calm", instance.StatusValue);
    }

    [Fact]
    public void A_provide_of_one_ember_is_read_by_an_ember_under_it_and_follows_its_input()
    {
        var (world, maker, body, jacket) = Tree();
        var (loop, runtime, outfit) = Attach(world, body, maker, """
            pack hearth.outfits

            ember Outfit {
              input tint: Color = #ff0000

              provide outfit.accent: Color = tint
            }
            """);
        world.Commit(new ProvideContext(world.Root, "outfit.accent", new ColorValue(0, 0, 1, 1)), maker.Id, LayerId.Session);
        var trim = runtime.Attach(EmberCompiler.Compile(Trim).Value, jacket.Id, maker.Id).Value;

        // The provide is posted at the first evaluation, lands when the tick re-enters intake, and the use binds and reads it in that same tick.
        Ticks(loop, 1);
        Assert.Equal(new ColorValue(1, 0, 0, 1), Accent(trim));
        Assert.Single(world.ContextOf(body.Id));
        Assert.Contains("\"kind\":\"color\"", world.ContextOf(body.Id)[0].Value.Json);

        world.Commit(new SetField(outfit.Component, outfit.Program.FieldIds["tint"], new ColorValue(0, 1, 0, 1)), maker.Id, LayerId.Session);
        Ticks(loop, 1);
        Assert.Equal(new ColorValue(0, 1, 0, 1), Accent(trim));
    }

    [Fact]
    public void A_default_reads_what_is_provided_when_the_ember_attaches()
    {
        var (world, maker, body, jacket) = Tree();
        const string source = """
            pack hearth.rules

            ember Walker {
              state limit: Float = use world.rules.maxSpeed
            }
            """;
        world.Commit(new ProvideContext(body.Id, "world.rules.maxSpeed", new FloatValue(3.5)), maker.Id, LayerId.Session);
        var (_, _, walker) = Attach(world, jacket, maker, source);
        Assert.Equal(new FloatValue(3.5), world.GetComponent(walker.Component)!.Fields.Get(walker.Program.FieldIds["limit"]));

        // With nothing provided, the default is left at zero and the use is a dormant dependency on record.
        var (other, otherMaker, _, otherJacket) = Tree();
        var (_, _, bare) = Attach(other, otherJacket, otherMaker, source);
        Assert.Equal(new FloatValue(0), other.GetComponent(bare.Component)!.Fields.Get(bare.Program.FieldIds["limit"]));
        Assert.Equal(ErrorCode.ContextMissing, Assert.Single(bare.Dormant).Code);
    }

    [Fact]
    public void A_kindling_test_provides_context_through_a_dotted_given()
    {
        var report = EmberTestRunner.Run(EmberCompiler.Compile("""
            pack hearth.outfits

            ember Trim {
              signal accent: Color = use outfit.accent
              signal speed: Float = use world.rules.maxSpeed

              test "reads what is provided" {
                given outfit.accent = #ff0000, world.rules.maxSpeed = 2
                when advance(0.1 s)
                expect accent == #ff0000, speed == 2
              }

              test "a provider that moves is read where it moves to" {
                given outfit.accent = #ff0000
                when advance(0.1 s)
                expect accent == #ff0000
                given outfit.accent = #00ff00
                when advance(0.1 s)
                expect accent == #00ff00
              }
            }
            """).Value);

        Assert.True(report.PassedAll, string.Join("; ", report.Failures.Select(static f => f.ToString())));
        Assert.Equal(2, report.Passed);
    }

    [Fact]
    public void A_use_that_nothing_types_or_that_is_read_at_two_types_is_refused()
    {
        var untyped = EmberCompiler.Compile("""
            pack hearth.mood

            ember Mood {
              event go

              on go -> {
                var x := use mood
                log("read")
              }
            }
            """);
        Assert.True(untyped.IsError);
        Assert.Contains("Nothing shows the type of \"mood\"", untyped.Error.Message);
        Assert.StartsWith("line:7 ", untyped.Error.Path);

        var twoTypes = EmberCompiler.Compile("""
            pack hearth.mood

            ember Mood {
              signal a: String = use mood
              signal b: Float = use mood
            }
            """);
        Assert.True(twoTypes.IsError);
        Assert.Contains("\"mood\" is a String where a Float is needed", twoTypes.Error.Message);

        var selfMismatch = EmberCompiler.Compile("""
            pack hearth.mood

            ember Mood {
              provide mood: Float = 1
              signal a: String = use mood
            }
            """);
        Assert.True(selfMismatch.IsError);
        Assert.Contains("\"mood\" is provided as a Float here and read as a String", selfMismatch.Error.Message);

        var raw = EmberCompiler.Compile("""
            pack hearth.mood

            ember Mood {
              provide mood: Raw = none
            }
            """);
        Assert.True(raw.IsError);
        Assert.Contains("which is not a type a context value can carry", raw.Error.Message);

        var unused = EmberCompiler.Compile("""
            pack hearth.mood

            ember Mood {
              signal a: String = use mood

              test "nothing reads the other name" {
                given other.thing = 1
                when advance(0.1 s)
                expect a == "x"
              }
            }
            """);
        Assert.True(unused.IsError);
        Assert.Contains("nothing in this Ember reads it", unused.Error.Message);
    }
}
