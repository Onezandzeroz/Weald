using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;

namespace Hearth.Kernel.Reactive;

/// <summary>
/// The instruction budget of one handler run. Checked at loop back-edges and calls; when it runs
/// out the handler stops at the next check with a typed error instead of hanging the session.
/// </summary>
public struct Fuel
{
    public Fuel(int budget)
    {
        Budget = budget;
        Remaining = budget;
    }

    public int Budget { get; }

    public int Remaining { get; private set; }

    public bool IsEmpty => Remaining <= 0;

    /// <summary>Spends <paramref name="instructions"/> units. Throws a typed error when the budget is spent.</summary>
    public void Spend(int instructions, string ember)
    {
        if (instructions > Remaining)
        {
            HearthException.Throw(new HearthError(ErrorCode.FuelExhausted, $"{ember} spent its fuel budget of {Budget} for this tick and stopped at the next check.", ember)
                .WithDetail("budget", Budget.ToString()).WithDetail("requested", instructions.ToString()).WithDetail("remaining", Remaining.ToString()));
        }

        Remaining -= instructions;
    }

    public void CheckPoint(string ember) => Spend(0, ember);
}

/// <summary>One queued handler: a priority, the Ember it belongs to, and the code to run under fuel.</summary>
public sealed record ScheduledHandler(int Priority, string Ember, Action<Fuel> Run)
{
    internal long Sequence;
}

/// <summary>
/// Queues handlers and runs them first in, first out within a priority. A handler that runs out of
/// fuel or fails is recorded as a typed error and skipped; the others still run.
/// </summary>
public sealed class HandlerQueue
{
    private readonly List<ScheduledHandler> _queue = [];

    private long _sequence;

    public int Count => _queue.Count;

    public long TotalRun { get; private set; }

    public void Enqueue(ScheduledHandler handler)
    {
        handler.Sequence = _sequence++;
        _queue.Add(handler);
        _queue.Sort(static (a, b) =>
        {
            var byPriority = a.Priority.CompareTo(b.Priority);
            return byPriority != 0 ? byPriority : a.Sequence.CompareTo(b.Sequence);
        });
    }

    public void Enqueue(int priority, string ember, Action<Fuel> run) => Enqueue(new ScheduledHandler(priority, ember, run));

    public void Clear() => _queue.Clear();

    /// <summary>Runs everything queued, FIFO within a priority. Errors are collected, never thrown, never silent.</summary>
    public int RunAll(List<HearthError> errors, int defaultFuel)
    {
        var snapshot = _queue.ToArray();
        _queue.Clear();
        var ran = 0;
        foreach (var handler in snapshot)
        {
            var fuel = new Fuel(defaultFuel);
            try
            {
                handler.Run(fuel);
                ran++;
            }
            catch (HearthException exception)
            {
                errors.Add(exception.Error.Path is null ? exception.Error.At(handler.Ember) : exception.Error);
            }
            catch (Exception exception)
            {
                errors.Add(new HearthError(ErrorCode.ExecutionError, exception.Message, handler.Ember));
            }
        }

        TotalRun += ran;
        return ran;
    }
}

/// <summary>What one tick did.</summary>
public sealed record TickReport(ulong Tick)
{
    public int Iterations { get; init; }

    public int Evaluations { get; init; }

    public int EventsRun { get; init; }

    public int Writes { get; init; }

    public ulong ChronicleLength { get; init; }

    public IReadOnlyList<HearthError> Errors { get; init; } = [];

    public override string ToString() => $"tick {Tick}: {Iterations} iteration(s), {Evaluations} evaluation(s), {EventsRun} event(s), {Writes} write(s), {Errors.Count} error(s)";
}

/// <summary>
/// The fixed-rate simulation loop. One tick runs five phases: intake, propagate, evaluate, events,
/// commit. Handler writes are held until the next intake, so no resident ever sees a half-finished
/// state. The loop re-enters intake until quiet, bounded by an iteration cap that is a typed error.
/// </summary>
public sealed class TickLoop
{
    public const int TicksPerSecond = 60;

    public static readonly TimeSpan TickLength = TimeSpan.FromSeconds(1.0 / TicksPerSecond);

    private readonly List<PendingWrite> _pending = [];

    private sealed record PendingWrite(ChangeSet Changes, ResidentId Actor, LayerId Layer);

    public TickLoop(World world, ReactiveGraph graph, HandlerQueue? handlers = null)
    {
        World = world;
        Graph = graph;
        Handlers = handlers ?? new HandlerQueue();
    }

    public World World { get; }

    public ReactiveGraph Graph { get; }

    public HandlerQueue Handlers { get; }

    /// <summary>The most times one tick may re-enter intake before it stops with <see cref="ErrorCode.IterationCapExceeded"/>.</summary>
    public int IterationCap { get; init; } = 8;

    /// <summary>Fuel granted to each handler run by default.</summary>
    public int DefaultFuel { get; init; } = 10_000;

    /// <summary>Virtual time: ticks since the loop started, as seconds. Randomness is seeded per Ember and time is virtual, so replay is exact.</summary>
    public double VirtualSeconds => (double)World.Tick / TicksPerSecond;

    /// <summary>Fires after the commit phase, for building the render packet and flushing replication.</summary>
    public event Action<TickReport>? AfterTick;

    /// <summary>Fires after each intake and before propagation, where bindings that follow the world's shape settle, as context values do.</summary>
    public event Action? AfterIntake;

    public int PendingWrites => _pending.Count;

    /// <summary>Queues a write to land at the next intake. Handlers use this so their writes never appear mid-phase.</summary>
    public void Post(ChangeSet changes, ResidentId actor, LayerId layer) => _pending.Add(new PendingWrite(changes, actor, layer));

    public void Post(Change change, ResidentId actor, LayerId layer) => Post(ChangeSet.Of(change), actor, layer);

    /// <summary>Advances the world by one tick.</summary>
    public TickReport Step()
    {
        var errors = new List<HearthError>();
        World.Tick++;
        var iterations = 0;
        var evaluations = 0;
        var events = 0;
        var writes = 0;

        while (true)
        {
            // 1 Intake: apply queued writes through the front door.
            var batch = _pending.ToArray();
            _pending.Clear();
            foreach (var write in batch)
            {
                var landed = World.Commit(write.Changes, write.Actor, write.Layer);
                if (landed.IsError)
                {
                    errors.Add(landed.Error);
                }
                else
                {
                    writes += landed.Value.Changes;
                }
            }

            // Bindings that follow the world's shape settle here, in the tick the change landed, before anything evaluates.
            AfterIntake?.Invoke();

            // 2 Propagate: field changes already marked their readers; delay edges become current now.
            if (iterations == 0)
            {
                Graph.BeginTick();
            }

            // 3 Evaluate: dirty signals in dependency order, each once. The last pass of the tick
            // closes the delay edges, so the next tick's delayed reads see this tick's results.
            evaluations += Graph.Evaluate();
            if (_pending.Count == 0)
            {
                Graph.EndTick();
            }

            // 4 Events: handlers run under fuel; their writes queue for the next intake.
            events += Handlers.RunAll(errors, DefaultFuel);

            iterations++;
            // A handler that emitted wakes more handlers: they run in this tick too, until the place is quiet or the cap is met.
            if ((_pending.Count == 0 && Handlers.Count == 0) || iterations >= IterationCap)
            {
                if (_pending.Count != 0)
                {
                    errors.Add(new HearthError(ErrorCode.IterationCapExceeded,
                        $"Tick {World.Tick} re-entered intake {iterations} times and still had {_pending.Count} pending write(s). They were dropped so the session goes on.",
                        null, null, new Dictionary<string, string> { ["cap"] = IterationCap.ToString(), ["dropped"] = _pending.Count.ToString() }));
                    _pending.Clear();
                }

                if (Handlers.Count != 0)
                {
                    errors.Add(new HearthError(ErrorCode.IterationCapExceeded,
                        $"Tick {World.Tick} ran handlers {iterations} times over and still had {Handlers.Count} queued. They were dropped so the session goes on.",
                        null, null, new Dictionary<string, string> { ["cap"] = IterationCap.ToString(), ["dropped"] = Handlers.Count.ToString() }));
                    Handlers.Clear();
                }

                break;
            }
        }

        // Nothing fails silently: every error of the tick is in the chronicle beside the state it concerns.
        foreach (var error in errors)
        {
            World.Commit(new Notice(error.ToString()), ResidentId.System, LayerId.Session);
        }

        var report = new TickReport(World.Tick)
        {
            Iterations = iterations,
            Evaluations = evaluations,
            EventsRun = events,
            Writes = writes,
            ChronicleLength = World.Chronicle.LastSequence,
            Errors = errors,
        };

        // 5 Commit: packet build and replication flush hang off this.
        AfterTick?.Invoke(report);
        return report;
    }

    public IEnumerable<TickReport> Run(int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            yield return Step();
        }
    }

    /// <summary>Runs in real time until <paramref name="stop"/> is true, one tick per <see cref="TickLength"/>, catching up to a bounded number of late ticks.</summary>
    public TickReport RunRealtime(Func<bool> stop, int maxCatchUp = 4, Action<TickReport>? onLateTick = null)
    {
        var next = DateTimeOffset.UtcNow;
        TickReport last = new(World.Tick);
        while (!stop())
        {
            var late = (int)Math.Floor((DateTimeOffset.UtcNow - next).TotalSeconds * TicksPerSecond);
            var ticks = Math.Clamp(late, 1, maxCatchUp);
            if (late > maxCatchUp && onLateTick is not null)
            {
                onLateTick(new TickReport(World.Tick) { Iterations = late });
            }

            for (var i = 0; i < ticks; i++)
            {
                last = Step();
            }

            next += TimeSpan.FromTicks(ticks * TickLength.Ticks);
            var wait = next - DateTimeOffset.UtcNow;
            if (wait > TimeSpan.Zero)
            {
                Thread.Sleep(wait);
            }
        }

        return last;
    }
}
