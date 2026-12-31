using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Machine = Hearth.Kernel.Vm.Vm;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>Statements, handlers, functions and tests of an Ember: the VM's control flow, events on the handler queue, and errors on the status.</summary>
public class KindlingRuntimeTests
{
    private static string Vectors => Path.Combine(TestRepo.Root, "specs", "kindling", "vectors");

    private sealed record Rig(World World, Resident Actor, Entity Subject, TickLoop Loop, EmberRuntime Runtime, EmberInstance Instance, CompiledEmber Program);

    /// <summary>A world with one entity, and the Ember attached to it. A sibling with one event is put there first when one is named.</summary>
    private static Rig RigFor(string source, WorldPolicy? policy = null, (string ShortName, string Event, (string Name, string Type)? Parameter)? sibling = null, Role role = Role.Maker)
    {
        var world = World.Create(policy: policy);
        var actor = Resident.Human("Mira", role);
        world.Join(actor);
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var subject = world.Commit(new AddEntity(world.Root, Name: "Subject"), ResidentId.System, LayerId.Session).Value.CreatedEntities[0];

        if (sibling is { } needed)
        {
            var schema = $"hearth.test.{needed.ShortName}";
            var registered = world.Schemas.Register(new Schemas.Schema
            {
                Name = schema,
                Major = 1,
                Minor = 0,
                Fields = [],
                Events = [new Schemas.PortDef { Id = 1, Name = needed.Event, Params = needed.Parameter is { } p ? new Dictionary<string, string> { [p.Name] = p.Type } : new Dictionary<string, string>() }],
            });
            Assert.True(registered.IsOk, registered.IsError ? registered.Error.ToString() : "ok");
            var added = world.Commit(new AddComponent(subject, schema, 1), ResidentId.System, LayerId.Session);
            Assert.True(added.IsOk, added.ToString());
        }

        var compiled = EmberCompiler.Compile(source);
        Assert.True(compiled.IsOk, compiled.IsError ? compiled.Error.ToString() : "ok");
        var attached = runtime.Attach(compiled.Value, subject, actor.Id);
        Assert.True(attached.IsOk, attached.IsError ? attached.Error.ToString() : "ok");
        return new Rig(world, actor, world.GetEntity(subject)!, loop, runtime, attached.Value, compiled.Value);
    }

    /// <summary>Runs the loop for a number of ticks. The loop's Run is lazy, so it is enumerated here.</summary>
    private static void Ticks(Rig rig, int count)
    {
        foreach (var _ in rig.Loop.Run(count))
        {
        }
    }

    private static Value? Field(Rig rig, string name) => rig.World.GetComponent(rig.Instance.Component)?.Fields.Get(rig.Instance.Program.FieldIds[name]);

    private static void Set(Rig rig, string name, Value value) =>
        Assert.True(rig.World.Commit(new SetField(rig.Instance.Component, rig.Instance.Program.FieldIds[name], value), rig.Actor.Id, LayerId.Session).IsOk);

    /// <summary>Raises one of the Ember's own events and runs one tick, which is when its handlers run and their writes land.</summary>
    private static void Raise(Rig rig, string eventName, params Slot[] arguments)
    {
        rig.Runtime.Raise(rig.Instance.Component, eventName, arguments);
        rig.Loop.Step();
    }

    private static IReadOnlyList<string> Notices(Rig rig) =>
        [.. rig.World.Chronicle.Since(0).Where(static e => e.Kind == OpKind.Notice).Select(static e => e.Note ?? string.Empty)];

    // ------------------------------------------------------------------ the reference

    [Fact]
    public void The_doors_own_tests_pass()
    {
        var compiled = EmberCompiler.Compile(File.ReadAllText(Path.Combine(Vectors, "door.kindling")));
        Assert.True(compiled.IsOk, compiled.IsError ? compiled.Error.ToString() : "ok");

        var report = EmberTestRunner.Run(compiled.Value);
        Assert.True(report.PassedAll, string.Join(Environment.NewLine, report.Failures.Select(static f => f.ToString())));
        Assert.Equal(1, report.Run);
    }

    // ------------------------------------------------------------------ handlers

    [Fact]
    public void A_handler_runs_when_its_event_is_raised_and_its_writes_land_through_the_front_door()
    {
        var rig = RigFor("""
            pack hearth.counters

            ember Counter {
              state count: Int = 0
              event ticked(by: Int)
              on ticked(by) -> count := count + by
            }
            """);
        Raise(rig, "ticked", Slot.Of(3L));
        Raise(rig, "ticked", Slot.Of(4L));

        Assert.Equal(new IntValue(7), Field(rig, "count"));
        var writes = rig.World.Chronicle.Since(0).Where(e => e.Kind == OpKind.SetField && e.FieldId == rig.Instance.Program.FieldIds["count"]).ToList();
        Assert.Equal(2, writes.Count);
        Assert.All(writes, static e => Assert.Equal(ResidentId.System, e.Actor));
    }

    [Fact]
    public void A_guard_that_holds_nothing_skips_the_handler()
    {
        var rig = RigFor("""
            pack hearth.counters

            ember Counter {
              state open: Bool = false
              state hits: Int = 0
              on Bell.rung when open -> hits := hits + 1
              on Bell.rung -> status := "closed"
            }
            """, sibling: ("Bell", "rung", null));
        var sibling = rig.Subject.Components.Single(id => id != rig.Instance.Component);

        rig.Runtime.Raise(sibling, "rung", []);
        rig.Loop.Step();
        Assert.Equal(new IntValue(0), Field(rig, "hits"));
        Assert.Equal(new StringValue("closed"), Field(rig, "status"));

        Set(rig, "open", new BoolValue(true));
        Ticks(rig, 1);

        rig.Runtime.Raise(sibling, "rung", []);
        rig.Loop.Step();
        Assert.Equal(new IntValue(1), Field(rig, "hits"));
        Assert.Equal(new StringValue("closed"), Field(rig, "status"));
    }

    [Fact]
    public void A_handler_on_a_sibling_that_is_not_there_is_dormant_and_the_rest_of_the_ember_runs()
    {
        var rig = RigFor("""
            pack hearth.counters

            ember Counter {
              event poke
              state hits: Int = 0
              state pokes: Int = 0
              on Bell.rung -> hits := hits + 1
              on poke -> pokes := pokes + 1
            }
            """);
        var dormant = Assert.Single(rig.Instance.Dormant);
        Assert.Equal(ErrorCode.Dormant, dormant.Code);

        Raise(rig, "poke");
        Assert.Equal(new IntValue(1), Field(rig, "pokes"));
        Assert.Contains(Notices(rig), static n => n.Contains("no sibling component has that schema name"));
    }

    [Fact]
    public void An_own_event_reaches_the_handler_that_listens_to_it_with_its_arguments()
    {
        var rig = RigFor("""
            pack hearth.bell

            ember Bell {
              event hit
              event rung(who: Resident)
              state count: Int = 0
              state ringer: Resident = none
              on hit -> count := count + 1; rung(ringer)
              on rung(who) -> log(who.name + " rang")
            }
            """);
        var alice = Resident.Human("Alice", Role.Visitor);
        rig.World.Join(alice);
        Set(rig, "ringer", new RefValue(alice.Id.Id));

        Raise(rig, "hit");

        Assert.Equal(new IntValue(1), Field(rig, "count"));
        Assert.Contains("Alice rang", Notices(rig));
    }

    [Fact]
    public void A_press_on_a_real_knock_component_toggles_the_door_through_its_functions()
    {
        var door = File.ReadAllText(Path.Combine(Vectors, "door.kindling"));
        var world = World.Create();
        var actor = Resident.Human("Mira", Role.Maker);
        world.Join(actor);
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var program = EmberCompiler.Compile(door).Value;
        var subject = world.Commit(new AddEntity(world.Root, Name: "Door"), actor.Id, LayerId.Session).Value.CreatedEntities[0];
        var registered = world.Schemas.Register(new Schemas.Schema
        {
            Name = "hearth.doors.Knock",
            Major = 1,
            Minor = 0,
            Fields = [],
            Events = [new Schemas.PortDef { Id = 1, Name = "pressed", Params = new Dictionary<string, string> { ["who"] = FieldType.RefToResident().ToCanonicalString() } }],
        });
        Assert.True(registered.IsOk, registered.ToString());
        var knock = world.Commit(new AddComponent(subject, "hearth.doors.Knock", 1), actor.Id, LayerId.Session).Value.CreatedComponents[0];
        var attached = runtime.Attach(program, subject, actor.Id);
        Assert.True(attached.IsOk, attached.ToString());
        var instance = attached.Value;
        var alice = Resident.Human("Alice", Role.Visitor);
        world.Join(alice);
        var rig = new Rig(world, actor, world.GetEntity(subject)!, loop, runtime, instance, program);

        Assert.Equal(1, runtime.Raise(knock, "pressed", [Slot.Of(alice.Id.Id)]));
        var report = loop.Step();

        Assert.Equal(new BoolValue(true), Field(rig, "open"));
        Assert.Equal(new RefValue(alice.Id.Id), Field(rig, "lastUser"));
        Assert.Empty(report.Errors);
        Assert.Equal("", ((StringValue)Field(rig, "status")!).Item);
    }

    // ------------------------------------------------------------------ errors

    [Fact]
    public void Fuel_exhaustion_lands_on_the_status_and_in_the_chronicle()
    {
        var rig = RigFor("""
            pack hearth.loops

            ember Looper {
              event go
              state n: Int = 0
              on go -> while true { n := n + 1 }
            }
            """);
        Raise(rig, "go");

        var status = ((StringValue)Field(rig, "status")!).Item;
        Assert.StartsWith("Looper spent its fuel budget", status);
        var notice = Assert.Single(Notices(rig));
        Assert.StartsWith("[FuelExhausted] Looper spent its fuel budget", notice);
        Assert.EndsWith("at line:6 column:18", notice);
        Assert.True(Field(rig, "n") is IntValue { Item: > 0 }, "the writes made before the budget ran out still land");
    }

    [Fact]
    public void A_division_by_zero_in_a_handler_lands_on_the_status_and_in_the_chronicle()
    {
        var rig = RigFor("""
            pack hearth.splitters

            ember Splitter {
              event split(by: Float)
              state each: Float = 0.0
              on split(by) -> each := 1.0 / by
            }
            """);
        Raise(rig, "split", Slot.Float(0));

        Assert.Equal(new StringValue("Division by zero."), Field(rig, "status"));
        var notice = Assert.Single(Notices(rig));
        Assert.StartsWith("[ExecutionError] Division by zero. at line:6 column:", notice);
    }

    [Fact]
    public void A_division_by_zero_in_a_signal_lands_on_the_status_and_in_the_chronicle_once()
    {
        var rig = RigFor("""
            pack hearth.splitters

            ember Splitter {
              state by: Float = 1.0
              signal each: Float = 1.0 / by
            }
            """);
        Ticks(rig, 3);
        Set(rig, "by", new FloatValue(0));
        Ticks(rig, 5);

        Assert.Equal(new StringValue("Division by zero."), Field(rig, "status"));
        Assert.Single(Notices(rig));
        Assert.Equal(ErrorCode.ExecutionError, rig.Instance.Signal("each")!.Status!.Code);
    }

    [Fact]
    public void A_recover_block_takes_the_error_and_the_status_stays_clear()
    {
        var rig = RigFor("""
            pack hearth.splitters

            ember Splitter {
              event split(by: Float)
              state each: Float = 0.0
              state fault: String = ""
              on split(by) -> {
                try { each := 1.0 / by }
                recover (e) { fault := e.code + ": " + e.message }
              }
            }
            """);
        Raise(rig, "split", Slot.Float(0));

        Assert.Equal(new StringValue(""), Field(rig, "status"));
        Assert.Equal(new StringValue("ExecutionError: Division by zero."), Field(rig, "fault"));
        Assert.Empty(Notices(rig));
    }

    [Fact]
    public void A_break_out_of_a_try_closes_its_recover()
    {
        var rig = RigFor("""
            pack hearth.loops

            ember Looper {
              event go
              state found: Int = 0
              on go -> {
                while true {
                  try {
                    if found >= 9 then break
                    found := found + 2
                  } recover (e) { status := "caught" }
                }
              }
            }
            """);
        Raise(rig, "go");

        Assert.Equal(new IntValue(10), Field(rig, "found"));
        Assert.Equal(new StringValue(""), Field(rig, "status"));
    }

    [Fact]
    public void A_denied_need_attaches_the_ember_dormant_with_a_typed_error()
    {
        var withheld = new WorldPolicy { WithheldScopes = new HashSet<string>(["audio.play"], StringComparer.Ordinal) };
        var rig = RigFor("""
            pack hearth.doors

            ember Door {
              needs [audio.play]

              event opened
              state open: Bool = false
              signal ready: Bool = !open
              on opened -> open := true
            }
            """, policy: withheld);
        Raise(rig, "opened");

        var denied = Assert.Single(rig.Instance.Dormant);
        Assert.Equal(ErrorCode.PermissionDenied, denied.Code);
        Assert.Equal("audio.play", denied["need"]);
        Assert.Equal("Door", denied["at"]);
        Assert.Contains(Notices(rig), static n => n.Contains("needs audio.play"));
        Assert.Equal(new BoolValue(false), Field(rig, "open"));
        Assert.Null(rig.Instance.SignalValue("ready"));
    }

    [Fact]
    public void A_need_names_an_engine_call_or_a_scope_and_each_is_judged_its_own_way()
    {
        var maker = Resident.Human("Mira", Role.Maker);
        var visitor = Resident.Human("Alice", Role.Visitor);

        // An engine call is met unless the world withholds it; a scope of the catalogue is met when the actor holds it.
        Assert.True(WorldPolicy.Open.Grants(maker, "audio.play"));
        Assert.True(WorldPolicy.Open.Grants(visitor, "audio.play"));
        Assert.False(WorldPolicy.Open.Grants(visitor, Scopes.CreateShape));
        Assert.True(WorldPolicy.Open.Grants(maker, Scopes.CreateShape));
        Assert.False(WorldPolicy.ReadOnly.Grants(maker, Scopes.CreateShape));
        Assert.True(WorldPolicy.ReadOnly.Grants(maker, "audio.play"));
        Assert.False(new WorldPolicy { WithheldScopes = new HashSet<string>(["audio.play"], StringComparer.Ordinal) }.Grants(maker, "audio.play"));
    }

    [Fact]
    public void An_ember_that_emits_at_itself_is_stopped_by_the_iteration_cap()
    {
        var rig = RigFor("""
            pack hearth.amps

            ember Amp {
              event ping
              on ping -> ping()
            }
            """);
        rig.Runtime.Raise(rig.Instance.Component, "ping", []);
        var report = rig.Loop.Step();

        Assert.Equal(ErrorCode.IterationCapExceeded, Assert.Single(report.Errors).Code);
        Assert.Contains(Notices(rig), static n => n.Contains("still had 1 queued"));
    }

    [Fact]
    public void A_wide_fan_out_stops_at_the_emit_cap_and_lands_on_the_status()
    {
        var rig = RigFor("""
            pack hearth.amps

            ember Amp {
              event ping
              event go
              on go -> {
                var i := 0
                while i < 100 {
                  ping()
                  i := i + 1
                }
              }
            }
            """);
        Raise(rig, "go");

        Assert.StartsWith("Amp emitted more than", ((StringValue)Field(rig, "status")!).Item);
        Assert.Contains(Notices(rig), static n => n.Contains("Amp emitted more than"));
    }

    // ------------------------------------------------------------------ functions and control flow

    [Fact]
    public void Functions_nest_to_their_cap_and_no_further()
    {
        var rig = RigFor("""
            pack hearth.nesters

            ember Nester {
              event go
              state depth: Int = 0
              fun down(n) { depth := n; down(n + 1) }
              on go -> down(0)
            }
            """);
        Raise(rig, "go");

        Assert.Equal(new StringValue($"Calls nest {Machine.MaxDepth} deep here, which is as far as an Ember's functions go."), Field(rig, "status"));
        Assert.Equal(new IntValue(Machine.MaxDepth - 2), Field(rig, "depth"));
    }

    [Fact]
    public void A_function_returns_its_value_to_its_caller()
    {
        var rig = RigFor("""
            pack hearth.maths

            ember Maths {
              event go
              state result: Int = 0
              fun square(x) { return x * x }
              fun sum(n) {
                if n <= 0 then return 0
                return n + sum(n - 1)
              }
              on go -> result := sum(10) + square(3)
            }
            """);
        Raise(rig, "go");

        Assert.Equal(new IntValue(64), Field(rig, "result"));
        Assert.Equal(new StringValue(""), Field(rig, "status"));
    }

    [Fact]
    public void A_while_loop_with_a_local_continue_and_break_adds_the_odds_below_nine()
    {
        var rig = RigFor("""
            pack hearth.maths

            ember Maths {
              event go
              state total: Int = 0
              on go -> {
                var n := 0
                var sum: Int = 0
                while n < 10 {
                  n := n + 1
                  if n % 2 == 0 then continue
                  if n == 9 then break
                  sum := sum + n
                }
                total := sum
              }
            }
            """);
        Raise(rig, "go");

        Assert.Equal(new IntValue(16), Field(rig, "total"));
    }
}
