using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Embers;

/// <summary>
/// The item changes that turn one value of a collection into another: what a body's write to a
/// list, a dictionary or a bag becomes at the front door, so a concurrent writer's changes land too.
/// An array, and any value that is not one of the three, is written whole and gives null here.
/// </summary>
internal static class CollectionChanges
{
    public static ChangeSet? Diff(ElementId holder, int fieldId, Value? before, Value after)
    {
        switch (before, after)
        {
            case (_, ListValue list):
                return before is ListValue or null ? ChangeSet.Of(List(holder, fieldId, before as ListValue ?? ListValue.Empty, list)) : null;
            case (_, MapValue map):
                return before is MapValue or null ? Keyed(holder, fieldId, (before as MapValue)?.Entries, map.Entries) : null;
            case (_, BagValue bag):
                return before is BagValue or null ? Keyed(holder, fieldId, (before as BagValue)?.Entries, bag.Entries) : null;
            default:
                return null;
        }
    }

    /// <summary>
    /// The common head and tail stay; the middle is removed and the new one inserted in its place.
    /// An addition at the very end is appends, each of which lands after whatever another writer added.
    /// </summary>
    private static IEnumerable<Change> List(ElementId holder, int fieldId, ListValue before, ListValue after)
    {
        var oldItems = before.Items;
        var newItems = after.Items;
        var head = 0;
        while (head < oldItems.Count && head < newItems.Count && Equals(oldItems[head], newItems[head]))
        {
            head++;
        }

        var tail = 0;
        while (tail < oldItems.Count - head && tail < newItems.Count - head && Equals(oldItems[oldItems.Count - 1 - tail], newItems[newItems.Count - 1 - tail]))
        {
            tail++;
        }

        var removed = oldItems.Count - head - tail;
        var added = newItems.Skip(head).Take(newItems.Count - head - tail).ToArray();
        if (removed == 0 && head == oldItems.Count)
        {
            foreach (var item in added)
            {
                yield return new AppendItem(holder, fieldId, item);
            }

            yield break;
        }

        for (var i = 0; i < removed; i++)
        {
            yield return new RemoveItemAt(holder, fieldId, head);
        }

        for (var i = 0; i < added.Length; i++)
        {
            yield return new InsertItem(holder, fieldId, head + i, added[i]);
        }
    }

    /// <summary>Each key written or added is set, each key dropped is removed; a key whose value did not change is left alone.</summary>
    private static ChangeSet Keyed(ElementId holder, int fieldId, IReadOnlyList<KeyValuePair<string, Value>>? before, IReadOnlyList<KeyValuePair<string, Value>> after)
    {
        var old = before?.ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal) ?? [];
        var changes = new List<Change>();
        foreach (var (key, value) in after)
        {
            if (!old.TryGetValue(key, out var had) || !Equals(had, value))
            {
                changes.Add(new SetKey(holder, fieldId, key, value));
            }
        }

        var kept = after.Select(static pair => pair.Key).ToHashSet(StringComparer.Ordinal);
        changes.AddRange(old.Keys.Where(key => !kept.Contains(key)).Select(key => (Change)new RemoveKey(holder, fieldId, key)));
        return ChangeSet.Of(changes);
    }
}
