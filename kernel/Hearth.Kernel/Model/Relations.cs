using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>One inbound edge: the holder's field that names a target.</summary>
public readonly record struct RelationRef(ElementId Holder, int FieldId);

/// <summary>
/// The reverse index over every relation. "Who references this?" is one dictionary lookup in every
/// editor, tool and agent query. The index is maintained by the front door as fields are written.
/// </summary>
public sealed class RelationIndex
{
    private readonly Dictionary<ElementId, List<RelationRef>> _inbound = [];

    private readonly Dictionary<(ElementId Holder, int FieldId), HashSet<ElementId>> _outbound = [];

    public IReadOnlyList<RelationRef> ReferencedBy(ElementId target) =>
        _inbound.TryGetValue(target, out var refs) ? refs : [];

    public int Count { get; private set; }

    /// <summary>Records that <paramref name="holder"/>.<paramref name="fieldId"/> names exactly <paramref name="targets"/>.</summary>
    public void Set(ElementId holder, int fieldId, IEnumerable<ElementId> targets)
    {
        var key = (holder, fieldId);
        var next = new HashSet<ElementId>(targets.Where(t => !t.IsEmpty));
        if (_outbound.TryGetValue(key, out var previous))
        {
            foreach (var old in previous)
            {
                if (!next.Contains(old))
                {
                    RemoveInbound(old, holder, fieldId);
                }
            }

            previous.Clear();
        }

        _outbound[key] = next;
        foreach (var target in next)
        {
            if (!_inbound.TryGetValue(target, out var refs))
            {
                refs = [];
                _inbound[target] = refs;
            }

            if (!refs.Contains(new RelationRef(holder, fieldId)))
            {
                refs.Add(new RelationRef(holder, fieldId));
                Count++;
            }
        }
    }

    /// <summary>Forgets every relation a holder names, used when the holder is removed.</summary>
    public void ForgetHolder(ElementId holder)
    {
        foreach (var key in _outbound.Keys.Where(k => k.Holder == holder).ToArray())
        {
            foreach (var target in _outbound[key])
            {
                RemoveInbound(target, key.Holder, key.FieldId);
            }

            _outbound.Remove(key);
        }
    }

    private void RemoveInbound(ElementId target, ElementId holder, int fieldId)
    {
        if (_inbound.TryGetValue(target, out var refs))
        {
            var count = refs.Count;
            refs.RemoveAll(r => r.Holder == holder && r.FieldId == fieldId);
            Count -= count - refs.Count;
            if (refs.Count == 0)
            {
                _inbound.Remove(target);
            }
        }
    }
}
