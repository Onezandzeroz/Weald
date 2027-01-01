using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;

namespace Hearth.Kernel.Values;

/// <summary>
/// Checks a value against its field type. Every failure is a typed error whose path names the
/// exact element, such as <c>Bold Kite/position[1]</c>, so a builder or a model can fix it in one turn.
/// </summary>
public static class ValueChecks
{
    public static Result<Value> Validate(FieldType type, Value value, string path)
    {
        HearthError Fail(string message, string at) => new HearthError(ErrorCode.ValidationFailed, message, at)
            .WithDetail("expected", type.ToCanonicalString())
            .WithDetail("actual", value?.ToJson() ?? "none");

        if (value is null)
        {
            return Fail($"Expected {type.ToCanonicalString()}, and no value was given.", path);
        }

        switch (type.Kind)
        {
            case FieldKind.Bool:
                return value is BoolValue ? value : Fail("Expected true or false.", path);
            case FieldKind.Int:
                return value is IntValue ? value : Fail("Expected an integer.", path);
            case FieldKind.Float:
                return value is FloatValue ? value : Fail("Expected a number.", path);
            case FieldKind.Duration:
                return value is DurationValue ? value : Fail("Expected a duration in seconds.", path);
            case FieldKind.Angle:
                return value is AngleValue { Radians: var radians } && double.IsFinite(radians) ? value : Fail("Expected an angle in radians.", path);
            case FieldKind.Time:
                return value is TimeValue ? value : Fail("Expected a time in seconds.", path);
            case FieldKind.String:
                return value is StringValue ? value : Fail("Expected a string.", path);
            case FieldKind.Enum:
                return value is EnumValue { Item.Length: > 0 } ? value : Fail("Expected an enum member name.", path);
            case FieldKind.Color:
                return value is ColorValue color && AreFinite(color.R, color.G, color.B, color.A) ? value : Fail("Expected a colour with four finite components.", path);
            case FieldKind.Vector:
                return value is VectorValue vector && AreFinite(vector.X, vector.Y, vector.Z) ? value : Fail("Expected a vector with three finite components.", path);
            case FieldKind.Quaternion:
                return value is QuaternionValue quaternion && AreFinite(quaternion.X, quaternion.Y, quaternion.Z, quaternion.W) ? value : Fail("Expected a quaternion with four finite components.", path);
            case FieldKind.Asset:
                return value is AssetValue { Hash.IsEmpty: false, Format.Length: > 0 } ? value : Fail("Expected an asset with a hash and a format.", path);
            case FieldKind.Ref:
                return value is RefValue ? value : Fail("Expected a reference.", path);
            case FieldKind.List:
            {
                if (value is not ListValue list)
                {
                    return Fail("Expected a list.", path);
                }

                for (var i = 0; i < list.Items.Count; i++)
                {
                    var check = Validate(type.Element!, list.Items[i], $"{path}[{i}]");
                    if (check.IsError)
                    {
                        return check;
                    }
                }

                return list;
            }

            case FieldKind.Set:
            {
                if (value is not SetValue set)
                {
                    return Fail("Expected a set.", path);
                }

                foreach (var item in set.Items)
                {
                    var check = Validate(type.Element!, item, path);
                    if (check.IsError)
                    {
                        return check;
                    }
                }

                return set;
            }

            case FieldKind.Array:
            {
                if (value is not ArrayValue array)
                {
                    return Fail("Expected an array.", path);
                }

                for (var i = 0; i < array.Items.Count; i++)
                {
                    var check = Validate(type.Element!, array.Items[i], $"{path}[{i}]");
                    if (check.IsError)
                    {
                        return check;
                    }
                }

                return array;
            }

            case FieldKind.Bag:
            {
                if (value is not BagValue bag)
                {
                    return Fail("Expected a bag.", path);
                }

                foreach (var (key, item) in bag.Entries)
                {
                    var check = Validate(type.Element!, item, $"{path}.{key}");
                    if (check.IsError)
                    {
                        return check;
                    }
                }

                return bag;
            }

            case FieldKind.Map:
            {
                if (value is not MapValue map)
                {
                    return Fail("Expected a map.", path);
                }

                if (type.Key is null || type.Key.Kind != FieldKind.String)
                {
                    return Fail("Map keys must be strings in format version 0.", path);
                }

                foreach (var (key, item) in map.Entries)
                {
                    var check = Validate(type.Element!, item, $"{path}.{key}");
                    if (check.IsError)
                    {
                        return check;
                    }
                }

                return map;
            }

            case FieldKind.Raw:
                return value is RawValue ? value : Fail("Expected raw data.", path);
            default:
                return Fail($"Unsupported kind {type.Kind}.", path);
        }
    }

    public static bool AreFinite(params double[] values) => values.All(double.IsFinite);

    /// <summary>
    /// Checks a value against the budget its field declares: how many elements a collection may hold
    /// and how many bytes any value may take. A field with no declaration has no budget.
    /// </summary>
    public static Result WithinBudget(FieldDef field, Value value, string path)
    {
        if (field.MaxElements is { } most && Count(value) is { } count && count > most)
        {
            return Result.Fail(new HearthError(ErrorCode.BudgetExceeded, $"{field.Name} holds {count} element(s), over its budget of {most}.", path)
                .WithDetail("budget", most.ToString()).WithDetail("actual", count.ToString()).WithDetail("unit", "elements"));
        }

        if (field.MaxBytes is { } bytes && SizeOf(value) > bytes)
        {
            return Result.Fail(new HearthError(ErrorCode.BudgetExceeded, $"{field.Name} takes {SizeOf(value)} byte(s), over its budget of {bytes}.", path)
                .WithDetail("budget", bytes.ToString()).WithDetail("actual", SizeOf(value).ToString()).WithDetail("unit", "bytes"));
        }

        return Result.Ok();
    }

    /// <summary>How many items a collection holds, or null for any other value.</summary>
    public static int? Count(Value value) => Items(value) is { } items ? items.Count : Entries(value)?.Count;

    private static IReadOnlyList<Value>? Items(Value value) => value switch
    {
        ListValue list => list.Items,
        SetValue set => set.Items,
        ArrayValue array => array.Items,
        _ => null,
    };

    private static IReadOnlyList<KeyValuePair<string, Value>>? Entries(Value value) => value switch
    {
        MapValue map => map.Entries,
        BagValue bag => bag.Entries,
        _ => null,
    };

    /// <summary>
    /// The bytes a value takes, in the kernel's own count: fixed sizes for scalars, UTF-8 lengths
    /// for text, and eight bytes of overhead for each collection and each keyed entry. Deterministic
    /// on every machine, so a budget means the same thing everywhere.
    /// </summary>
    public static long SizeOf(Value value) => value switch
    {
        BoolValue => 1,
        IntValue or FloatValue or DurationValue or AngleValue or TimeValue => 8,
        StringValue text => System.Text.Encoding.UTF8.GetByteCount(text.Item),
        EnumValue member => System.Text.Encoding.UTF8.GetByteCount(member.Item),
        ColorValue => 16,
        VectorValue => 24,
        QuaternionValue => 32,
        RefValue => 16,
        AssetValue asset => 32 + System.Text.Encoding.UTF8.GetByteCount(asset.Format),
        RawValue raw => System.Text.Encoding.UTF8.GetByteCount(raw.Json),
        ListValue list => 8 + list.Items.Sum(SizeOf),
        SetValue set => 8 + set.Items.Sum(SizeOf),
        ArrayValue array => 8 + array.Items.Sum(SizeOf),
        MapValue or BagValue => 8 + Entries(value)!.Sum(pair => System.Text.Encoding.UTF8.GetByteCount(pair.Key) + 8 + SizeOf(pair.Value)),
        _ => 0,
    };

    /// <summary>The type of a value, as far as the value alone reveals it. Collection element types are not recovered.</summary>
    public static FieldType TypeOf(Value value) => value.Kind switch
    {
        FieldKind.Bool => FieldType.Bool,
        FieldKind.Int => FieldType.Int,
        FieldKind.Float => FieldType.Float,
        FieldKind.String => FieldType.String,
        FieldKind.Color => FieldType.Color,
        FieldKind.Vector => FieldType.Vector,
        FieldKind.Quaternion => FieldType.Quaternion,
        FieldKind.Duration => FieldType.Duration,
        FieldKind.Angle => FieldType.Angle,
        FieldKind.Time => FieldType.Time,
        FieldKind.Asset => FieldType.AssetOf("any"),
        FieldKind.Ref => FieldType.RefToEntity(),
        FieldKind.List => FieldType.ListOf(FieldType.Raw),
        FieldKind.Map => FieldType.MapOf(FieldType.String, FieldType.Raw),
        FieldKind.Set => FieldType.SetOf(FieldType.Raw),
        FieldKind.Array => FieldType.ArrayOf(FieldType.Raw),
        FieldKind.Bag => FieldType.BagOf(FieldType.Raw),
        _ => FieldType.Raw,
    };
}
