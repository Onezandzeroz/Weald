using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;

namespace Hearth.Kernel.Reactive;

/// <summary>A world field a signal reads. When the field changes, every signal bound to it is marked dirty.</summary>
public readonly record struct FieldRef(ElementId Holder, int FieldId);

/// <summary>
/// A derived value with named dependencies. A signal describes its inputs instead of being wired to
/// them, so the kernel can derive update order from the graph and compute each node once per change.
/// Phase 0 signals are C# nodes, which stand in for compiled Ember signals until the VM lands.
/// </summary>
public abstract class SignalNode
{
    private readonly List<SignalNode> _dependencies = [];

    private readonly List<SignalNode> _delayed = [];

    private readonly List<FieldRef> _fields = [];

    public string Name { get; }

    protected SignalNode(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
    }

    public IReadOnlyList<SignalNode> Dependencies => _dependencies;

    /// <summary>Dependencies read as of the previous tick. A delay edge is the one legal way to break a cycle.</summary>
    public IReadOnlyList<SignalNode> DelayedDependencies => _delayed;

    public IReadOnlyList<FieldRef> Fields => _fields;

    /// <summary>Position in the kernel-derived evaluation order. Builders never set an update-order number, because there is none to set.</summary>
    public int TopologicalOrder { get; internal set; } = -1;

    public bool Dirty { get; internal set; }

    /// <summary>
    /// Bumps when a node's value changes, so readers can tell a fresh value from a stale one. A node
    /// clears <see cref="Changed"/> in <see cref="Evaluate"/> when its value stayed the same, and then
    /// the version does not move: nothing downstream re-evaluates for it, and a delay that feeds itself stops.
    /// </summary>
    public ulong Version { get; private set; }

    /// <summary>
    /// Whether the last evaluation changed the node's value. An evaluation clears it when the value stayed
    /// the same; it is true again before the next evaluation starts.
    /// </summary>
    protected bool Changed { get; set; } = true;

    public long Evaluations { get; private set; }

    /// <summary>The last error this node raised. Cleared on the next successful evaluation. Nothing fails silently.</summary>
    public HearthError? Status { get; private set; }

    public bool IsBroken => TopologicalOrder < 0;

    protected void DependsOn(params SignalNode[] nodes)
    {
        foreach (var node in nodes)
        {
            if (!_dependencies.Contains(node))
            {
                _dependencies.Add(node);
            }
        }
    }

    protected void DelayedBy(params SignalNode[] nodes)
    {
        foreach (var node in nodes)
        {
            if (!_delayed.Contains(node))
            {
                _delayed.Add(node);
            }
        }
    }

    protected void Reads(ElementId holder, int fieldId) => _fields.Add(new FieldRef(holder, fieldId));

    /// <summary>A field read found after the node was built, as when the provider of a context value it reads moves. The graph wires it.</summary>
    internal void Watch(FieldRef field) => _fields.Add(field);

    /// <summary>Drops a field read that no longer applies.</summary>
    internal void Forget(FieldRef field) => _fields.Remove(field);

    /// <summary>Recomputes the value from its inputs. Called at most once per evaluation pass while dirty.</summary>
    protected abstract void Evaluate();

    internal void Run()
    {
        Changed = true;
        try
        {
            Evaluate();
            Status = null;
        }
        catch (HearthException exception)
        {
            Status = exception.Error;
        }
        catch (Exception exception)
        {
            // A node that throws anything else has a bug. It is still a typed error, with the node named.
            Status = new HearthError(ErrorCode.ExecutionError, exception.Message, Name);
        }

        if (Changed)
        {
            Version++;
        }

        Evaluations++;
        Dirty = false;
    }

    public override string ToString() => Name;
}

/// <summary>Carries a typed error across a delegate boundary, such as a handler or a signal written in C#. The VM returns errors instead.</summary>
public sealed class HearthException(Exception inner, HearthError error) : Exception(error.ToString(), inner)
{
    public HearthError Error { get; } = error;

    public static void Throw(HearthError error) => throw new HearthException(new InvalidOperationException(error.Message), error);
}
