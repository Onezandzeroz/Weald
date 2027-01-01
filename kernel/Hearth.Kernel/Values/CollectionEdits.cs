using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;

namespace Hearth.Kernel.Values;

/// <summary>
/// The changes to one item of a collection, each giving the whole value it produces. The front door
/// plans them as writes of that value, starting from the latest one it has planned for the field, so
/// concurrent writers both land: a list takes each other's items, a dictionary settles each key by
/// its last editor, and a bag keeps each item under its own id. An array takes no item change: it
/// merges as a whole.
/// </summary>
public static class CollectionEdits
{
    /// <summary>The empty collection of a type, for a field nothing has written yet.</summary>
    public static Value? EmptyOf(FieldType type) => type.Kind switch
    {
        FieldKind.List => ListValue.Empty,
        FieldKind.Array => ArrayValue.Empty,
        FieldKind.Map => MapValue.Empty,
        FieldKind.Bag => BagValue.Empty,
        FieldKind.Set => SetValue.Empty,
        _ => null,
    };

    public static Result<Value> SetAt(FieldDef field, Value? current, int index, Value value)
    {
        if (current is ListValue list)
        {
            var check = ValidateItem(field, value, $"[{index}]");
            if (check.IsError)
            {
                return check;
            }

            return InRange(index, list.Items.Count) ? new ListValue(Replaced(list.Items, index, value)) : OutOfRange(field, index, list.Items.Count);
        }

        if (current is ArrayValue array)
        {
            var check = ValidateItem(field, value, $"[{index}]");
            if (check.IsError)
            {
                return check;
            }

            return InRange(index, array.Items.Count) ? new ArrayValue(Replaced(array.Items, index, value)) : OutOfRange(field, index, array.Items.Count);
        }

        return WrongKind(field, "a list or an array");
    }

    /// <summary>Adds to the end of the list as it stands, so concurrent adds land one after the other.</summary>
    public static Result<Value> Append(FieldDef field, Value? current, Value value)
    {
        if (current is not ListValue list)
        {
            return current is ArrayValue
                ? Result<Value>.Fail(new HearthError(ErrorCode.ValidationFailed, $"{field.Name} is an array, which merges as a whole: write the whole value.", field.Name))
                : WrongKind(field, "a list");
        }

        var check = ValidateItem(field, value, $"[{list.Items.Count}]");
        if (check.IsError)
        {
            return check;
        }

        return new ListValue([.. list.Items, value]);
    }

    /// <summary>Inserts at an index from zero to the count; the count appends.</summary>
    public static Result<Value> Insert(FieldDef field, Value? current, int index, Value value)
    {
        if (current is not ListValue list)
        {
            return current is ArrayValue
                ? Result<Value>.Fail(new HearthError(ErrorCode.ValidationFailed, $"{field.Name} is an array, which merges as a whole: write the whole value.", field.Name))
                : WrongKind(field, "a list");
        }

        var check = ValidateItem(field, value, $"[{index}]");
        if (check.IsError)
        {
            return check;
        }

        if (index < 0 || index > list.Items.Count)
        {
            return OutOfRange(field, index, list.Items.Count, atEnd: true);
        }

        var items = new List<Value>(list.Items.Count + 1);
        items.AddRange(list.Items.Take(index));
        items.Add(value);
        items.AddRange(list.Items.Skip(index));
        return new ListValue(items);
    }

    public static Result<Value> RemoveAt(FieldDef field, Value? current, int index)
    {
        if (current is not ListValue list)
        {
            return WrongKind(field, "a list");
        }

        if (index < 0 || index >= list.Items.Count)
        {
            return OutOfRange(field, index, list.Items.Count);
        }

        return new ListValue(list.Items.Where((_, at) => at != index).ToArray());
    }

    public static Result<Value> SetKey(FieldDef field, Value? current, string key, Value value)
    {
        if (string.IsNullOrEmpty(key))
        {
            return Result<Value>.Fail(new HearthError(ErrorCode.ValidationFailed, "A key of a dictionary or a bag is not empty.", field.Name));
        }

        var check = ValidateItem(field, value, $".{key}");
        if (check.IsError)
        {
            return check;
        }

        if (current is MapValue map)
        {
            return new MapValue(map.Entries.Where(pair => pair.Key != key).Append(new KeyValuePair<string, Value>(key, value)));
        }

        if (current is BagValue bag)
        {
            return new BagValue(bag.Entries.Where(pair => pair.Key != key).Append(new KeyValuePair<string, Value>(key, value)));
        }

        return WrongKind(field, "a dictionary or a bag");
    }

    /// <summary>A key that is already gone is no change, so two writers may remove one key.</summary>
    public static Result<Value> RemoveKey(FieldDef field, Value? current, string key)
    {
        if (current is MapValue map)
        {
            return new MapValue(map.Entries.Where(pair => pair.Key != key));
        }

        if (current is BagValue bag)
        {
            return new BagValue(bag.Entries.Where(pair => pair.Key != key));
        }

        return WrongKind(field, "a dictionary or a bag");
    }

    private static Result<Value> ValidateItem(FieldDef field, Value value, string at)
    {
        var check = ValueChecks.Validate(field.Type.Element!, value, $"{field.Name}{at}");
        return check.IsError ? Result<Value>.Fail(check.Error) : check;
    }

    private static bool InRange(int index, int count) => index >= 0 && index < count;

    private static IReadOnlyList<Value> Replaced(IReadOnlyList<Value> items, int index, Value value)
    {
        var copy = items.ToArray();
        copy[index] = value;
        return copy;
    }

    private static Result<Value> OutOfRange(FieldDef field, int index, int count, bool atEnd = false)
    {
        var last = atEnd ? count : count - 1;
        return Result<Value>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Index {index} is outside {field.Name}, which runs from 0 to {last}.", field.Name)
            .WithDetail("index", index.ToString()).WithDetail("count", count.ToString()));
    }

    private static Result<Value> WrongKind(FieldDef field, string wanted) =>
        Result<Value>.Fail(new HearthError(ErrorCode.ValidationFailed, $"{field.Name} is a {field.Type.ToCanonicalString()}, and an item change needs {wanted}.", field.Name)
            .WithDetail("expected", wanted).WithDetail("found", field.Type.ToCanonicalString()));
}
