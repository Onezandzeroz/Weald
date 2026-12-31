using System.Numerics;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kindling.Grammar;

namespace Hearth.Kernel.Tests;

/// <summary>The Door of the Kindling specification, compiled and running on the tick loop.</summary>
public class EmberTests
{
    private const string DoorSource = """
        pack hearth.doors

        ember Door {
          needs [audio.play]

          param openAngle: Angle = 95 deg
          param openTime: Duration = 0.6 s

          input locked: Bool = false
          input opener: Resident = none

          output isOpen: Bool = open

          event onOpened(who: Resident)
          event onClosed

          state open: Bool (sync: owner)
          state lastUser: Resident (sync: owner)

          signal t: Float = smooth(open ? 1 : 0, openTime)
          signal angle: Angle = t * openAngle

          drive Leaf.rotation := angle
        }
        """;

    private sealed record Rig(World World, Resident Maker, Entity Door, Entity? Leaf, TickLoop Loop, EmberRuntime Runtime, EmberInstance Instance, CompiledEmber Program);

    private static Rig RigFor(string source, bool leaf = true)
    {
        var world = World.Create();
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var owner = Scene.Add(world, world.Root, "Door", maker.Id);
        Entity? child = null;
        if (leaf)
        {
            child = Scene.Add(world, owner.Id, "Leaf", maker.Id);
            Scene.Attach(world, child, "core.mesh", maker.Id, fields: new Dictionary<int, Value> { [1] = new AssetValue(ContentHash.Of("door-leaf"), "glb") });
        }

        var compiled = EmberCompiler.Compile(source);
        Assert.True(compiled.IsOk, compiled.IsError ? compiled.Error.ToString() : "ok");
        var attached = runtime.Attach(compiled.Value, owner.Id, maker.Id);
        Assert.True(attached.IsOk, attached.IsError ? attached.Error.ToString() : "ok");
        return new Rig(world, maker, owner, child, loop, runtime, attached.Value, compiled.Value);
    }

    /// <summary>Runs the loop for a number of ticks. The loop's Run is lazy, so it is enumerated here.</summary>
    private static void Ticks(Rig rig, int count)
    {
        foreach (var _ in rig.Loop.Run(count))
        {
        }
    }

    private static double Degrees(Rig rig, string signal) => ((AngleValue)rig.Instance.SignalValue(signal)!).Degrees;

    private static double Yaw(Entity leaf) => 2.0 * Math.Atan2(leaf.Rotation!.Y, leaf.Rotation.W) * 180.0 / Math.PI;

    [Fact]
    public void The_door_compiles_into_its_component_schema()
    {
        var compiled = EmberCompiler.Compile(DoorSource).Value;

        Assert.Equal("hearth.doors.Door", compiled.Schema.Name);
        Assert.Equal(1, compiled.Schema.Major);
        Assert.Equal(["openAngle", "openTime", "locked", "opener", "isOpen", "open", "lastUser", "status"], compiled.Schema.Fields.Select(static f => f.Name));
        var fields = compiled.Schema.Fields.ToDictionary(static f => f.Name, StringComparer.Ordinal);
        Assert.Equal(FieldKind.Angle, fields["openAngle"].Type.Kind);
        Assert.Equal(95.0, ((AngleValue)fields["openAngle"].Default!).Degrees, 9);
        Assert.Equal(0.6, ((DurationValue)fields["openTime"].Default!).Seconds, 9);
        Assert.Equal(ReplicationPolicy.Lww, fields["openAngle"].Replication);
        Assert.Equal(ReplicationPolicy.None, fields["locked"].Replication);
        Assert.Equal(ReplicationPolicy.Lww, fields["open"].Replication);
        Assert.Equal(ReplicationPolicy.None, fields["isOpen"].Replication);
        Assert.Equal("ref(resident)", fields["opener"].Type.ToCanonicalString());
        Assert.Equal(OnTargetRemoved.Clear, fields["opener"].Relation!.OnRemoved);
        Assert.Equal(["onOpened", "onClosed"], compiled.Schema.Events.Select(static e => e.Name));
        Assert.Equal("ref(resident)", compiled.Schema.Events[0].Params["who"]);
        Assert.Empty(compiled.Schema.Events[1].Params);
        Assert.Equal(["audio.play"], compiled.Schema.Needs);
        Assert.True(SchemaRules.Validate(compiled.Schema).IsOk);

        Assert.Equal(["t", "angle"], compiled.Signals.Select(static s => s.Name));
        Assert.Equal(DelayKind.Smooth, Assert.Single(compiled.Delays).Spec.Kind);
        Assert.Equal(FieldKind.Float, compiled.Delays[0].Spec.Type.Kind);
        Assert.Equal(("Leaf", "rotation"), (compiled.Drives[0].Type, compiled.Drives[0].Member));
        Assert.Equal(FieldKind.Angle, compiled.Drives[0].ValueType.Kind);
        Assert.False(compiled.Hash.IsEmpty);
    }

    [Fact]
    public void Compiled_code_is_cached_by_its_text_and_field_ids_survive_reordering()
    {
        var compiled = EmberCompiler.Compile(DoorSource).Value;
        Assert.Same(compiled, EmberCompiler.Compile(DoorSource).Value);

        var reordered = DoorSource.Replace("  param openAngle: Angle = 95 deg\n  param openTime: Duration = 0.6 s\n", "  param openTime: Duration = 0.6 s\n  param openAngle: Angle = 95 deg\n", StringComparison.Ordinal);
        var other = EmberCompiler.Compile(reordered).Value;
        Assert.NotEqual(compiled.Hash, other.Hash);
        Assert.Equal(compiled.FieldIds.OrderBy(static p => p.Key), other.FieldIds.OrderBy(static p => p.Key));
        Assert.Equal(compiled.Schema.Events.Select(static e => e.Id), other.Schema.Events.Select(static e => e.Id));
    }

    [Fact]
    public void The_drive_turns_the_doors_leaf_over_its_open_time()
    {
        var rig = RigFor(DoorSource);
        var leaf = rig.Leaf!;
        Ticks(rig, 2);

        Assert.Empty(rig.Instance.Dormant);
        Assert.Equal("hearth.doors.Door", rig.World.GetComponent(rig.Instance.Component)!.SchemaName);
        Assert.Equal(0.0, ((FloatValue)rig.Instance.SignalValue("t")!).Item, 9);
        Assert.Equal(0.0, Yaw(leaf), 9);
        Assert.False(((BoolValue)rig.World.GetComponent(rig.Instance.Component)!.Fields.Get(rig.Program.FieldIds["isOpen"])!).Item);

        Scene.Set(rig.World, rig.Instance.Component, rig.Program.FieldIds["open"], new BoolValue(true), rig.Maker.Id);

        // Halfway through its time: a cubic ease is exactly half done at half its time. The drive's
        // write goes through the front door and lands in the same tick.
        Ticks(rig, 18);
        Assert.Equal(0.5, ((FloatValue)rig.Instance.SignalValue("t")!).Item, 9);
        Assert.Equal(47.5, Degrees(rig, "angle"), 9);
        Assert.Equal(47.5, Yaw(leaf), 9);
        Assert.Equal(0.0, leaf.Rotation!.X, 9);
        Assert.Equal(0.0, leaf.Rotation.Z, 9);

        Ticks(rig, 18);
        Assert.Equal(1.0, ((FloatValue)rig.Instance.SignalValue("t")!).Item, 9);
        Assert.Equal(95.0, Degrees(rig, "angle"), 9);
        Assert.Equal(95.0, Yaw(leaf), 9);

        var draw = Assert.Single(PacketBuilder.Build(rig.World, 1).Draws, d => d.EntityId == new UInt128(leaf.Id.Upper, leaf.Id.Lower));
        Assert.Equal(0.0, draw.Transform[1], 6);
        Assert.Equal(Math.Abs(Math.Cos(95.0 * Math.PI / 180.0)), Math.Abs(draw.Transform[0]), 6);
        Assert.Equal(Math.Sin(95.0 * Math.PI / 180.0), Math.Abs(draw.Transform[2]), 6);
    }

    [Fact]
    public void An_idle_ember_evaluates_nothing()
    {
        var rig = RigFor(DoorSource);
        Ticks(rig, 2);
        Scene.Set(rig.World, rig.Instance.Component, rig.Program.FieldIds["open"], new BoolValue(true), rig.Maker.Id);
        Ticks(rig, 40);
        Assert.All(rig.Instance.Nodes, static node => Assert.Null(node.Status));

        var evaluations = rig.Instance.Nodes.Sum(static n => n.Evaluations);
        var versions = rig.Instance.Nodes.Select(static n => n.Version).ToArray();
        Ticks(rig, 120);

        Assert.Equal(evaluations, rig.Instance.Nodes.Sum(static n => n.Evaluations));
        Assert.Equal(versions, rig.Instance.Nodes.Select(static n => n.Version).ToArray());
        Assert.Equal(95.0, Yaw(rig.Leaf!), 9);
    }

    [Fact]
    public void A_signal_computes_once_per_change()
    {
        var rig = RigFor("""
            pack hearth.sum

            ember Sum {
              param a: Float = 1
              param b: Float = 2
              param c: Float = 3
              signal total: Float = a + b
            }
            """);
        Ticks(rig, 2);
        var total = rig.Instance.Signal("total")!;
        var before = total.Evaluations;
        Assert.Equal(3.0, ((FloatValue)rig.Instance.SignalValue("total")!).Item, 9);

        Scene.Set(rig.World, rig.Instance.Component, rig.Program.FieldIds["a"], new FloatValue(10), rig.Maker.Id);
        Ticks(rig, 1);
        Assert.Equal(before + 1, total.Evaluations);
        Assert.Equal(12.0, ((FloatValue)rig.Instance.SignalValue("total")!).Item, 9);

        // A field nothing reads moves nothing.
        Scene.Set(rig.World, rig.Instance.Component, rig.Program.FieldIds["c"], new FloatValue(9), rig.Maker.Id);
        Ticks(rig, 3);
        Assert.Equal(before + 1, total.Evaluations);
    }

    [Fact]
    public void Previous_accumulates_once_a_tick_and_delay_holds_a_value_for_its_time()
    {
        var rig = RigFor("""
            pack hearth.time

            ember Counting {
              param x: Float = 0
              signal c: Int = previous(c) + 1
              signal d: Float = delay(x, 2 s)
            }
            """);
        Ticks(rig, 10);
        Assert.Equal(10L, ((IntValue)rig.Instance.SignalValue("c")!).Item);
        Ticks(rig, 5);
        Assert.Equal(15L, ((IntValue)rig.Instance.SignalValue("c")!).Item);

        Scene.Set(rig.World, rig.Instance.Component, rig.Program.FieldIds["x"], new FloatValue(5), rig.Maker.Id);
        Ticks(rig, 120);
        Assert.Equal(0.0, ((FloatValue)rig.Instance.SignalValue("d")!).Item, 9);
        Ticks(rig, 3);
        Assert.Equal(5.0, ((FloatValue)rig.Instance.SignalValue("d")!).Item, 9);
    }

    [Fact]
    public void A_cycle_with_no_delay_is_refused_naming_each_signal()
    {
        var compiled = EmberCompiler.Compile("""
            pack hearth.loop

            ember Looping {
              signal a: Float = b + 1
              signal b: Float = a + 1
            }
            """);

        Assert.True(compiled.IsError);
        Assert.Equal(ErrorCode.CycleDetected, compiled.Error.Code);
        Assert.Contains("a (line 4)", compiled.Error.Message);
        Assert.Contains("b (line 5)", compiled.Error.Message);
        Assert.Equal("a;b", compiled.Error["nodes"]);
    }

    [Fact]
    public void A_sampled_read_breaks_a_cycle_without_waking_its_reader()
    {
        var rig = RigFor("""
            pack hearth.sample

            ember Sampling {
              signal a: Float = sample(b) + 1
              signal b: Float = a + 1
            }
            """);
        Ticks(rig, 20);

        Assert.Equal(1.0, ((FloatValue)rig.Instance.SignalValue("a")!).Item, 9);
        Assert.Equal(2.0, ((FloatValue)rig.Instance.SignalValue("b")!).Item, 9);
        Assert.Equal(1L, rig.Instance.Signal("a")!.Evaluations);
        Assert.Equal(1L, rig.Instance.Signal("b")!.Evaluations);
    }

    [Fact]
    public void An_angle_times_an_angle_is_an_error_naming_both_spans()
    {
        var compiled = EmberCompiler.Compile("""
            pack hearth.turn

            ember Turning {
              param openAngle: Angle = 95 deg
              signal squared: Angle = openAngle * openAngle
            }
            """);

        Assert.True(compiled.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, compiled.Error.Code);
        Assert.Equal("line:5 column:27", compiled.Error.Path);
        Assert.Contains("An Angle cannot be multiplied by an Angle", compiled.Error.Message);
        Assert.Equal("line:5 column:27", compiled.Error["left"]);
        Assert.Equal("line:5 column:39", compiled.Error["right"]);
    }

    [Fact]
    public void An_undeclared_name_is_an_error_at_its_span()
    {
        var compiled = EmberCompiler.Compile("""
            pack hearth.names

            ember Naming {
              param a: Float = 1
              signal s: Float = a + missing
            }
            """);

        Assert.True(compiled.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, compiled.Error.Code);
        Assert.Equal("line:5 column:25", compiled.Error.Path);
        Assert.Contains("\"missing\" is not declared", compiled.Error.Message);
        Assert.Equal("a param, input, state, signal or parameter of this Ember", compiled.Error["expected"]);
    }

    [Fact]
    public void Division_by_zero_lands_on_the_node_as_a_typed_error()
    {
        var rig = RigFor("""
            pack hearth.zero

            ember Zero {
              param divisor: Float = 0
              signal rate: Float = 1 / divisor
            }
            """);
        Ticks(rig, 2);

        var status = rig.Instance.Signal("rate")!.Status;
        Assert.NotNull(status);
        Assert.Equal(ErrorCode.ExecutionError, status.Code);
        Assert.Equal("Division by zero.", status.Message);
        Assert.Equal("line:5 column:24", status.Path);
    }

    [Fact]
    public void A_drive_to_a_missing_target_is_dormant_and_the_signals_still_run()
    {
        var rig = RigFor(DoorSource, leaf: false);
        Ticks(rig, 2);

        var dormant = Assert.Single(rig.Instance.Dormant);
        Assert.Equal(ErrorCode.Dormant, dormant.Code);
        Assert.Contains("Nothing here is called Leaf", dormant.Message);
        Assert.Equal(0.0, ((FloatValue)rig.Instance.SignalValue("t")!).Item, 9);
    }

    [Fact]
    public void The_same_ticks_give_the_same_values_in_two_worlds()
    {
        List<double> Run()
        {
            var rig = RigFor(DoorSource);
            Ticks(rig, 3);
            Scene.Set(rig.World, rig.Instance.Component, rig.Program.FieldIds["open"], new BoolValue(true), rig.Maker.Id);
            var values = new List<double>();
            for (var i = 0; i < 45; i++)
            {
                Ticks(rig, 1);
                values.Add(rig.Leaf!.Rotation!.Y);
            }

            return values;
        }

        var first = Run();
        var second = Run();
        Assert.Equal(45, first.Count);
        Assert.Equal(first, second);
        Assert.Equal(first[^1].ToString("R"), second[^1].ToString("R"));
    }

    [Fact]
    public void A_guard_of_the_bell_vector_checks_to_a_bool()
    {
        var bell = Hearth.Kindling.Parser.Parse(File.ReadAllText(Path.Combine(TestRepo.SpecPath("kindling", "vectors"), "handlers.kindling"))).Value.Embers[0];
        var count = bell.States[0];
        var checker = new ExpressionChecker([new Variable(count.Name, ValueKind.State, FieldType.Int, 1, 0)]);

        var guard = checker.Check(Hearth.Kindling.Grammar.Syntax.ParseExpression(bell.Handlers[0].Guard!, bell.Handlers[0].GuardAt!.Value).Value);

        Assert.True(guard.IsOk, guard.IsError ? guard.Error.ToString() : "ok");
        Assert.Equal(FieldKind.Bool, guard.Value.Type.Kind);
    }
}
