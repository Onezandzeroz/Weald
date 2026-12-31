using System.Numerics;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;

namespace Hearth.Kernel.Reactive;

/// <summary>
/// The signals-first reactive core. Native component properties and user signals sit in one
/// dependency graph; the kernel derives evaluation order from it, marks dirty forward, and computes
/// each dirty node exactly once per pass. An idle graph costs nothing to evaluate.
/// </summary>
public sealed class ReactiveGraph
{
    private readonly List<SignalNode> _nodes = [];

    private readonly Dictionary<SignalNode, List<SignalNode>> _dependents = [];

    private readonly Dictionary<FieldRef, List<SignalNode>> _byField = [];

    private readonly Dictionary<SignalNode, List<SignalNode>> _delayedBy = [];

    private readonly List<SignalNode> _delayedPending = [];

    private bool _delayedInitialised;

    private readonly List<SignalNode> _dirty = [];

    private bool _topologyStale = true;

    public IReadOnlyList<SignalNode> Nodes => _nodes;

    public int DirtyCount => _dirty.Count;

    /// <summary>True when every node has a place in the evaluation order.</summary>
    public bool IsBuilt => !_topologyStale;

    public void Add(SignalNode node)
    {
        if (_nodes.Contains(node))
        {
            return;
        }

        _nodes.Add(node);
        foreach (var dependency in node.Dependencies.Concat(node.DelayedDependencies))
        {
            Add(dependency);
        }

        foreach (var field in node.Fields)
        {
            if (!_byField.TryGetValue(field, out var readers))
            {
                readers = [];
                _byField[field] = readers;
            }

            readers.Add(node);
        }

        foreach (var dependency in node.DelayedDependencies)
        {
            if (!_delayedBy.TryGetValue(dependency, out var readers))
            {
                readers = [];
                _delayedBy[dependency] = readers;
            }

            readers.Add(node);
        }

        _topologyStale = true;
    }

    public bool Remove(SignalNode node)
    {
        if (!_nodes.Remove(node))
        {
            return false;
        }

        foreach (var (field, readers) in _byField)
        {
            readers.Remove(node);
        }

        _delayedBy.Remove(node);
        foreach (var readers in _delayedBy.Values)
        {
            readers.Remove(node);
        }

        _delayedPending.Remove(node);
        _delayedInitialised = false;
        _dirty.Remove(node);
        node.Dirty = false;
        _topologyStale = true;
        return true;
    }

    /// <summary>
    /// Derives the evaluation order. Ordinary edges must form a directed acyclic graph; delay edges
    /// are left out of the ordering, because they read the previous tick and so cannot race. A cycle
    /// with no delay edge is a compile error that names the nodes in it.
    /// </summary>
    public Result Build()
    {
        _dependents.Clear();
        foreach (var node in _nodes)
        {
            node.TopologicalOrder = -1;
            foreach (var dependency in node.Dependencies)
            {
                if (!_dependents.TryGetValue(dependency, out var list))
                {
                    list = [];
                    _dependents[dependency] = list;
                }

                list.Add(node);
            }
        }

        // Kahn's algorithm over ordinary edges.
        var indegree = _nodes.ToDictionary(static n => n, static n => n.Dependencies.Count);
        var ready = new Queue<SignalNode>(_nodes.Where(n => indegree[n] == 0));
        var order = 0;
        while (ready.Count > 0)
        {
            var node = ready.Dequeue();
            node.TopologicalOrder = order++;
            if (_dependents.TryGetValue(node, out var dependents))
            {
                foreach (var dependent in dependents)
                {
                    if (--indegree[dependent] == 0)
                    {
                        ready.Enqueue(dependent);
                    }
                }
            }
        }

        var stuck = _nodes.Where(static n => n.TopologicalOrder < 0).ToArray();
        if (stuck.Length > 0)
        {
            // Walk one cycle in edge order so the message reads the way the builder would trace it.
            var remaining = stuck.ToHashSet();
            var ordered = new List<string>();
            var current = stuck[0];
            while (true)
            {
                ordered.Add(current.Name);
                remaining.Remove(current);
                var next = current.Dependencies.FirstOrDefault(remaining.Contains);
                if (next is null)
                {
                    break;
                }

                current = next;
            }

            // Nodes stuck downstream of the cycle follow the cycle itself in the message.
            ordered.AddRange(remaining.Select(static n => n.Name));

            var names = ordered.ToArray();
            return Result.Fail(new HearthError(ErrorCode.CycleDetected,
                $"{stuck.Length} signal(s) form a cycle with no delay edge: {string.Join(" -> ", names)}. Break it with previous(x), delay(x, t) or sample(x).")
                .WithDetail("nodes", string.Join(";", names)));
        }

        _topologyStale = false;
        return Result.Ok();
    }

    /// <summary>Marks a node dirty and pushes the mark forward to everything that depends on it, transitively. Touches no values.</summary>
    public int Invalidate(SignalNode node)
    {
        if (node.TopologicalOrder < 0)
        {
            return 0;
        }

        var marked = 0;
        var stack = new Stack<SignalNode>();
        stack.Push(node);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current.Dirty)
            {
                continue;
            }

            current.Dirty = true;
            _dirty.Add(current);
            marked++;
            if (_dependents.TryGetValue(current, out var dependents))
            {
                foreach (var dependent in dependents)
                {
                    stack.Push(dependent);
                }
            }
        }

        return marked;
    }

    /// <summary>Marks every signal that reads a world field. Returns how many were marked.</summary>
    public int InvalidateField(ElementId holder, int fieldId) =>
        _byField.TryGetValue(new FieldRef(holder, fieldId), out var readers)
            ? readers.Where(node => !node.Dirty).Sum(Invalidate)
            : 0;

    /// <summary>
    /// Wires a field read a node found after it was added, as when the provider of a context value it
    /// reads appears. Topology does not change: a field is an edge from the world, not from a node.
    /// </summary>
    public void Watch(SignalNode node, FieldRef field)
    {
        if (!_byField.TryGetValue(field, out var readers))
        {
            readers = [];
            _byField[field] = readers;
        }

        if (readers.Contains(node))
        {
            return;
        }

        node.Watch(field);
        readers.Add(node);
    }

    /// <summary>Unwires a field read a node no longer makes, so a change in that field no longer marks it dirty.</summary>
    public void Unwatch(SignalNode node, FieldRef field)
    {
        if (_byField.TryGetValue(field, out var readers))
        {
            readers.Remove(node);
        }

        node.Forget(field);
    }

    /// <summary>
    /// Called once at the start of every tick. Delay edges do not propagate dirty marks, so their
    /// readers are marked here, which is the moment the previous tick's values become current. The
    /// readers were queued as their sources changed during the previous tick, so a tick in which no
    /// delay source moved costs nothing here, however many the graph holds.
    /// </summary>
    public int BeginTick()
    {
        var marked = 0;
        if (!_delayedInitialised)
        {
            // The first tick initialises every delayed read.
            _delayedInitialised = true;
            foreach (var readers in _delayedBy.Values)
            {
                foreach (var reader in readers.Where(static r => !r.Dirty))
                {
                    marked += Invalidate(reader);
                }
            }
        }
        else
        {
            foreach (var reader in _delayedPending.Distinct().Where(static r => !r.Dirty))
            {
                marked += Invalidate(reader);
            }
        }

        _delayedPending.Clear();
        return marked;
    }

    /// <summary>
    /// Called once at the end of every tick, after evaluation. It closes the tick for the loop's
    /// phases; the delayed readers of a source that changed were already queued by <see cref="Evaluate"/>
    /// at the moment the source ran, so there is nothing left to compare here.
    /// </summary>
    public void EndTick()
    {
    }

    /// <summary>Mark everything dirty, for the first tick or after a graph edit.</summary>
    public int InvalidateAll()
    {
        var marked = 0;
        foreach (var node in _nodes.Where(static n => !n.Dirty))
        {
            marked += Invalidate(node);
        }

        return marked;
    }

    /// <summary>
    /// Evaluates every dirty node in dependency order, each exactly once. Returns how many ran.
    /// A node whose dependency is dirty is itself dirty, so it always runs after that dependency.
    /// </summary>
    public int Evaluate()
    {
        if (_topologyStale)
        {
            var built = Build();
            if (built.IsError)
            {
                HearthException.Throw(built.Error!);
            }
        }

        if (_dirty.Count == 0)
        {
            return 0;
        }

        _dirty.Sort(static (a, b) => a.TopologicalOrder.CompareTo(b.TopologicalOrder));
        var ran = 0;
        foreach (var node in _dirty)
        {
            if (node.Dirty)
            {
                var version = node.Version;
                node.Run();
                ran++;

                // A delay source that changed during this tick wakes its readers at the next one. Queued
                // here, at the change, an idle graph has nothing to scan when the tick ends.
                if (node.Version != version && _delayedBy.TryGetValue(node, out var readers))
                {
                    _delayedPending.AddRange(readers);
                }
            }
        }

        _dirty.Clear();
        return ran;
    }

    /// <summary>Subscribes to a world so that every chronicled field change marks its readers dirty.</summary>
    public void Bind(World world)
    {
        world.Changed += e =>
        {
            if (e.FieldId != 0 && e.Kind is OpKind.SetField)
            {
                InvalidateField(e.Target, e.FieldId);
            }
        };
    }
}
