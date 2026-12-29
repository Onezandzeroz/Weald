using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;
using Hearth.Kernel.Chronicles;

namespace Hearth.Kernel.Tests;

public class ReactiveTests
{
    /// <summary>
    /// A signal that sums its inputs, like a compiled Ember expression would, and logs its evaluations.
    /// The fluent methods expose the protected declarations so tests can build any graph shape.
    /// </summary>
    private sealed class TestNode(string name) : SignalNode(name)
    {
        private readonly List<SignalNode> _inputs = [];

        public double Value { get; private set; }

        public List<string> Log { get; } = [];

        public TestNode Depends(params SignalNode[] nodes)
        {
            DependsOn(nodes);
            _inputs.AddRange(nodes);
            return this;
        }

        public TestNode After(params SignalNode[] nodes)
        {
            DelayedBy(nodes);
            return this;
        }

        public TestNode Reading(ElementId holder, int fieldId)
        {
            Reads(holder, fieldId);
            return this;
        }

        protected override void Evaluate()
        {
            Value = _inputs.Sum(input => input is TestNode node ? node.Value : 0);
            Log.Add(Name);
        }
    }

    private static ReactiveGraph Built(params SignalNode[] nodes)
    {
        var graph = new ReactiveGraph();
        foreach (var node in nodes)
        {
            graph.Add(node);
        }

        var built = graph.Build();
        Assert.True(built.IsOk, built.IsError ? built.Error!.ToString() : "ok");
        return graph;
    }

    [Fact]
    public void An_idle_graph_costs_nothing_to_evaluate()
    {
        var a = new TestNode("a");
        var b = new TestNode("b").Depends(a);
        var c = new TestNode("c").Depends(b);
        var graph = Built(a, b, c);

        graph.InvalidateAll();
        Assert.Equal(3, graph.Evaluate());
        Assert.Equal(0, graph.Evaluate());
        Assert.Equal(0, graph.BeginTick());
        Assert.Equal(0, graph.Evaluate());
        Assert.Equal(1, a.Evaluations);
        Assert.Equal(1, b.Evaluations);
        Assert.Equal(1, c.Evaluations);
    }

    [Fact]
    public void Each_node_computes_once_per_change_and_only_when_an_input_changed()
    {
        var a = new TestNode("a");
        var b = new TestNode("b");
        var sum = new TestNode("sum").Depends(a, b);
        var doubleIt = new TestNode("double").Depends(sum);
        var unrelated = new TestNode("unrelated");
        var graph = Built(a, b, sum, doubleIt, unrelated);
        graph.InvalidateAll();
        graph.Evaluate();

        // Two invalidations before one pass still cost one evaluation each, and only on the path from a.
        graph.Invalidate(a);
        graph.Invalidate(a);
        Assert.Equal(3, graph.Evaluate());
        Assert.Equal(2, a.Evaluations);
        Assert.Equal(2, sum.Evaluations);
        Assert.Equal(2, doubleIt.Evaluations);
        Assert.Equal(1, unrelated.Evaluations);
        Assert.Equal(1, b.Evaluations);
    }

    [Fact]
    public void Evaluation_order_is_derived_from_the_graph_whatever_order_nodes_were_added_in()
    {
        var a = new TestNode("a");
        var b = new TestNode("b").Depends(a);
        var c = new TestNode("c").Depends(b);
        var d = new TestNode("d").Depends(c, a);

        var graph = Built(d, c, b, a);

        Assert.True(a.TopologicalOrder < b.TopologicalOrder);
        Assert.True(b.TopologicalOrder < c.TopologicalOrder);
        Assert.True(c.TopologicalOrder < d.TopologicalOrder);
        graph.Invalidate(a);
        graph.Evaluate();
        Assert.Equal(["b", "c", "d"], b.Log.Concat(c.Log).Concat(d.Log));
    }

    [Fact]
    public void A_cycle_without_a_delay_edge_is_rejected_and_names_its_nodes()
    {
        var a = new TestNode("a");
        var b = new TestNode("b").Depends(a);
        var c = new TestNode("c").Depends(b);
        a.Depends(c);
        var graph = new ReactiveGraph();
        graph.Add(c);

        var built = graph.Build();

        Assert.True(built.IsError);
        Assert.Equal(ErrorCode.CycleDetected, built.Error!.Code);
        Assert.Contains("c -> b -> a", built.Error.Message);
        Assert.Contains("delay(x, t)", built.Error.Message);
    }

    [Fact]
    public void A_delay_edge_breaks_a_cycle_and_costs_nothing_while_its_source_is_still()
    {
        var source = new TestNode("source");
        var previous = new TestNode("previous").After(source);
        var graph = new ReactiveGraph();
        graph.Add(source);
        graph.Add(previous);
        var built = graph.Build();
        Assert.True(built.IsOk, built.IsError ? built.Error!.ToString() : "ok");

        // Tick one initialises the delayed read.
        Assert.Equal(1, graph.BeginTick());
        Assert.Equal(1, graph.Evaluate());
        graph.EndTick();

        // A still source marks nothing: evaluation grows with changed inputs only.
        Assert.Equal(0, graph.BeginTick());
        Assert.Equal(0, graph.Evaluate());
        graph.EndTick();

        // The source changes, as a field write would make it. The delayed reader has no ordinary
        // edge from the source, so it does not run in the same pass.
        graph.Invalidate(source);
        Assert.Equal(1, graph.DirtyCount);
        Assert.Equal(1, graph.Evaluate());
        Assert.Equal(1, previous.Evaluations);

        // It runs at the next tick boundary, exactly once.
        graph.EndTick();
        Assert.Equal(1, graph.BeginTick());
        Assert.Equal(1, graph.Evaluate());
        Assert.Equal(2, previous.Evaluations);
        graph.EndTick();
        Assert.Equal(0, graph.BeginTick());
    }

    [Fact]
    public void A_delay_edge_turns_a_cycle_into_an_accumulator_that_advances_once_per_tick()
    {
        // counter = previous + 1, where previous is counter one tick late. Legal only because of the delay.
        var counter = new TestNode("counter");
        var previous = new TestNode("previous").After(counter);
        counter.Depends(previous);
        var graph = new ReactiveGraph();
        graph.Add(counter);
        Assert.True(graph.Build().IsOk);

        var evaluations = 0;
        for (var tick = 0; tick < 10; tick++)
        {
            graph.BeginTick();
            evaluations += graph.Evaluate();
            graph.EndTick();
        }

        Assert.Equal(20, evaluations);
        Assert.Equal(10, counter.Evaluations);
        Assert.Equal(10, previous.Evaluations);
    }

    [Fact]
    public void A_world_field_change_marks_its_readers_dirty_once()
    {
        var (world, maker, room) = Scene.Build();
        var light = Scene.Attach(world, room, "core.light", maker.Id);
        var range = Scene.Field(light.Schema!, "range");
        var reader = new TestNode("reads range").Reading(light.Id, range);
        var graph = Built(reader);
        graph.Bind(world);
        graph.InvalidateAll();
        graph.Evaluate();
        Assert.Equal(1, reader.Evaluations);

        Scene.Set(world, light.Id, range, new FloatValue(5), maker.Id);
        Assert.Equal(1, graph.DirtyCount);
        Assert.Equal(1, graph.Evaluate());
        Assert.Equal(2, reader.Evaluations);

        // Writing the same value again is not a change: nothing is marked.
        Scene.Set(world, light.Id, range, new FloatValue(5), maker.Id);
        Assert.Equal(0, graph.DirtyCount);
        Assert.Equal(0, graph.Evaluate());
    }

    [Fact]
    public void A_handler_that_runs_out_of_fuel_is_recorded_and_the_others_still_run()
    {
        var (world, maker, _) = Scene.Build();
        var handlers = new HandlerQueue();
        var loop = new TickLoop(world, Built(new TestNode("unused")), handlers) { DefaultFuel = 100 };
        var ran = new List<string>();
        handlers.Enqueue(0, "Greedy", fuel => fuel.Spend(500, "Greedy"));
        handlers.Enqueue(0, "Honest", _ => ran.Add("Honest"));

        var report = loop.Step();

        Assert.Equal(["Honest"], ran);
        Assert.Single(report.Errors);
        Assert.Equal(ErrorCode.FuelExhausted, report.Errors[0].Code);
        Assert.Equal("Greedy", report.Errors[0].Path);
        Assert.Contains(world.Chronicle.All, e => e.Kind == OpKind.Notice && e.Note!.Contains("Greedy"));
    }

    [Fact]
    public void A_tick_that_never_settles_stops_at_the_iteration_cap()
    {
        var (world, maker, room) = Scene.Build();
        var handlers = new HandlerQueue();
        var loop = new TickLoop(world, Built(new TestNode("unused")), handlers) { IterationCap = 4 };
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        var fired = 0;
        void Buzzer(Fuel _)
        {
            fired++;
            loop.Post(new SetField(room.Id, nameId, new StringValue($"buzz {fired}")), maker.Id, LayerId.Session);
            handlers.Enqueue(0, "Buzzer", Buzzer);
        }

        handlers.Enqueue(0, "Buzzer", Buzzer);

        var report = loop.Step();

        Assert.Equal(4, report.Iterations);
        Assert.Equal(4, fired);
        Assert.Equal(0, loop.PendingWrites);
        Assert.Contains(report.Errors, e => e.Code == ErrorCode.IterationCapExceeded);
        Assert.Contains(world.Chronicle.All, e => e.Kind == OpKind.Notice && e.Note!.Contains("IterationCapExceeded"));
    }

    [Fact]
    public void Handler_writes_land_at_the_next_intake_not_mid_phase()
    {
        var (world, maker, room) = Scene.Build();
        var handlers = new HandlerQueue();
        var loop = new TickLoop(world, Built(new TestNode("unused")), handlers);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        string? seenBySecond = null;
        handlers.Enqueue(0, "First", _ => loop.Post(new SetField(room.Id, nameId, new StringValue("changed")), maker.Id, LayerId.Session));
        handlers.Enqueue(0, "Second", _ => seenBySecond = room.Name);

        var report = loop.Step();

        Assert.Equal("Room", seenBySecond);
        Assert.Equal("changed", room.Name);
        Assert.Equal(2, report.Iterations);
        Assert.Equal(1, report.Writes);
        Assert.Equal(2, report.EventsRun);
    }

    [Fact]
    public void The_loop_advances_virtual_time_and_fires_commit()
    {
        var (world, _, _) = Scene.Build();
        var commits = 0;
        var loop = new TickLoop(world, Built(new TestNode("unused")));
        loop.AfterTick += _ => commits++;

        var reports = loop.Run(60).ToList();

        Assert.Equal(60, reports.Count);
        Assert.Equal(60UL, world.Tick);
        Assert.Equal(1.0, loop.VirtualSeconds);
        Assert.Equal(60, commits);
        Assert.All(reports, r => Assert.Empty(r.Errors));
        Assert.All(reports, r => Assert.Equal(0, r.Evaluations));
    }
}
