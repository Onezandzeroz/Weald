using System.Text.Json;
using Hearth.Kernel.Ids;

namespace Hearth.Kernel.Values;

/// <summary>
/// One field value. The hierarchy is the type table of the entity model: values, collections, assets
/// and relations. Every value has one canonical JSON form (see <see cref="ValueJson"/>), so two
/// structures with equal values hash equal. Phase 0 uses reference types for clarity; hot paths
/// gain dense representations later without changing this contract.
/// </summary>
public abstract record Value
{
    public abstract FieldKind Kind { get; }

    /// <summary>Writes the canonical JSON form. With a type the form is bare; without one it is tagged.</summary>
    public abstract void Write(Utf8JsonWriter writer, FieldType? type);

    public string ToJson(FieldType? type = null) => ValueJson.Serialize(this, type);

    /// <summary>Normalises negative zero, which JSON cannot tell from positive zero.</summary>
    internal static double Normalize(double value) => value == 0.0 ? 0.0 : value;
}

public sealed record BoolValue(bool Item) : Value
{
    public override FieldKind Kind => FieldKind.Bool;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => w.WriteBooleanValue(((BoolValue)v).Item), this);
}

public sealed record IntValue(long Item) : Value
{
    public override FieldKind Kind => FieldKind.Int;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => w.WriteNumberValue(((IntValue)v).Item), this);
}

public sealed record FloatValue : Value
{
    public FloatValue(double item) => Item = Normalize(item);

    public double Item { get; }

    public override FieldKind Kind => FieldKind.Float;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => ValueJson.WriteFloat(w, ((FloatValue)v).Item), this);

    public override string ToString() => Item.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed record StringValue(string Item) : Value
{
    public override FieldKind Kind => FieldKind.String;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => w.WriteStringValue(((StringValue)v).Item), this);
}

/// <summary>A member of a named enum, held by name so the schema can add members without a format change.</summary>
public sealed record EnumValue(string Item) : Value
{
    public override FieldKind Kind => FieldKind.Enum;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => w.WriteStringValue(((EnumValue)v).Item), this);
}

public sealed record ColorValue : Value
{
    public ColorValue(double r, double g, double b, double a)
    {
        R = Normalize(r);
        G = Normalize(g);
        B = Normalize(b);
        A = Normalize(a);
    }

    public double R { get; }

    public double G { get; }

    public double B { get; }

    public double A { get; }

    public override FieldKind Kind => FieldKind.Color;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) =>
    {
        var c = (ColorValue)v;
        w.WriteStartArray();
        ValueJson.WriteFloat(w, c.R);
        ValueJson.WriteFloat(w, c.G);
        ValueJson.WriteFloat(w, c.B);
        ValueJson.WriteFloat(w, c.A);
        w.WriteEndArray();
    }, this);
}

public sealed record VectorValue : Value
{
    public VectorValue(double x, double y, double z)
    {
        X = Normalize(x);
        Y = Normalize(y);
        Z = Normalize(z);
    }

    public double X { get; }

    public double Y { get; }

    public double Z { get; }

    public override FieldKind Kind => FieldKind.Vector;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) =>
    {
        var p = (VectorValue)v;
        w.WriteStartArray();
        ValueJson.WriteFloat(w, p.X);
        ValueJson.WriteFloat(w, p.Y);
        ValueJson.WriteFloat(w, p.Z);
        w.WriteEndArray();
    }, this);
}

public sealed record QuaternionValue : Value
{
    public QuaternionValue(double x, double y, double z, double w)
    {
        X = Normalize(x);
        Y = Normalize(y);
        Z = Normalize(z);
        W = Normalize(w);
    }

    public double X { get; }

    public double Y { get; }

    public double Z { get; }

    public double W { get; }

    public static QuaternionValue Identity { get; } = new(0, 0, 0, 1);

    public override FieldKind Kind => FieldKind.Quaternion;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) =>
    {
        var q = (QuaternionValue)v;
        w.WriteStartArray();
        ValueJson.WriteFloat(w, q.X);
        ValueJson.WriteFloat(w, q.Y);
        ValueJson.WriteFloat(w, q.Z);
        ValueJson.WriteFloat(w, q.W);
        w.WriteEndArray();
    }, this);
}

/// <summary>A span of time in seconds.</summary>
public sealed record DurationValue : Value
{
    public DurationValue(double seconds) => Seconds = Normalize(seconds);

    public double Seconds { get; }

    public override FieldKind Kind => FieldKind.Duration;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => ValueJson.WriteFloat(w, ((DurationValue)v).Seconds), this);
}

/// <summary>An angle in radians. Kindling writes angles in degrees, <c>95 deg</c>, and the value keeps radians.</summary>
public sealed record AngleValue : Value
{
    public AngleValue(double radians) => Radians = Normalize(radians);

    public double Radians { get; }

    /// <summary>The angle in degrees, for messages and the inspector.</summary>
    public double Degrees => Radians * 180.0 / Math.PI;

    public override FieldKind Kind => FieldKind.Angle;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => ValueJson.WriteFloat(w, ((AngleValue)v).Radians), this);

    public override string ToString() => $"{Degrees.ToString(System.Globalization.CultureInfo.InvariantCulture)} deg";
}

/// <summary>A point in virtual time, in seconds since the session started.</summary>
public sealed record TimeValue : Value
{
    public TimeValue(double seconds) => Seconds = Normalize(seconds);

    public double Seconds { get; }

    public override FieldKind Kind => FieldKind.Time;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) => ValueJson.WriteFloat(w, ((TimeValue)v).Seconds), this);
}

/// <summary>A content-addressed asset. The format is the runtime format, such as <c>glb</c>.</summary>
public sealed record AssetValue(ContentHash Hash, string Format) : Value
{
    public override FieldKind Kind => FieldKind.Asset;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) =>
    {
        var a = (AssetValue)v;
        w.WriteStartObject();
        w.WriteString("format", a.Format);
        w.WriteString("hash", a.Hash.ToString());
        w.WriteEndObject();
    }, this);
}

/// <summary>A typed edge to an entity or a component. The relation's declaration on the field says what the edge means.</summary>
public sealed record RefValue(ElementId Target) : Value
{
    /// <summary>An empty relation of cardinality one, written as <c>null</c>.</summary>
    public static RefValue None { get; } = new(ElementId.Empty);

    public bool IsNone => Target.IsEmpty;

    public override FieldKind Kind => FieldKind.Ref;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, static (w, v) =>
    {
        var target = ((RefValue)v).Target;
        if (target.IsEmpty)
        {
            w.WriteNullValue();
        }
        else
        {
            w.WriteStringValue(target.ToString());
        }
    }, this);
}

/// <summary>An ordered sequence. Order is content: two lists with the same items in a different order are different.</summary>
public sealed record ListValue : Value
{
    public ListValue(IReadOnlyList<Value> items) => Items = items;

    public static ListValue Empty { get; } = new([]);

    public IReadOnlyList<Value> Items { get; }

    public override FieldKind Kind => FieldKind.List;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, (w, v) =>
    {
        w.WriteStartArray();
        var elementType = type?.Element;
        foreach (var item in ((ListValue)v).Items)
        {
            item.Write(w, elementType);
        }

        w.WriteEndArray();
    }, this);

    public bool Equals(ListValue? other) => other is not null && ValueEquality.SequenceEquals(Items, other.Items);

    public override int GetHashCode() => ValueEquality.Hash(Items);
}

/// <summary>
/// An ordered sequence that merges as a whole. It holds what a <see cref="ListValue"/> holds; what
/// differs is how concurrent writes settle, which the field's type declares.
/// </summary>
public sealed record ArrayValue : Value
{
    public ArrayValue(IReadOnlyList<Value> items) => Items = items;

    public static ArrayValue Empty { get; } = new([]);

    public IReadOnlyList<Value> Items { get; }

    public override FieldKind Kind => FieldKind.Array;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, (w, v) =>
    {
        w.WriteStartArray();
        var elementType = type?.Element;
        foreach (var item in ((ArrayValue)v).Items)
        {
            item.Write(w, elementType);
        }

        w.WriteEndArray();
    }, this);

    public bool Equals(ArrayValue? other) => other is not null && ValueEquality.SequenceEquals(Items, other.Items);

    public override int GetHashCode() => ValueEquality.Hash(Items);
}

/// <summary>
/// Items keyed by an id the writer minted, so two equal items stay distinct. Kept sorted by
/// ordinal id so the canonical form does not depend on insertion order. A concurrent add lands
/// under its own id whatever else was added meanwhile.
/// </summary>
public sealed record BagValue : Value
{
    public BagValue(IEnumerable<KeyValuePair<string, Value>> entries)
    {
        var sorted = entries.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
        for (var i = 1; i < sorted.Length; i++)
        {
            if (sorted[i - 1].Key == sorted[i].Key)
            {
                throw new ArgumentException($"Duplicate bag id \"{sorted[i].Key}\".", nameof(entries));
            }
        }

        Entries = sorted;
    }

    public static BagValue Empty { get; } = new([]);

    public IReadOnlyList<KeyValuePair<string, Value>> Entries { get; }

    public override FieldKind Kind => FieldKind.Bag;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, (w, v) =>
    {
        w.WriteStartObject();
        var elementType = type?.Element;
        foreach (var (key, item) in ((BagValue)v).Entries)
        {
            w.WritePropertyName(key);
            item.Write(w, elementType);
        }

        w.WriteEndObject();
    }, this);

    public bool Equals(BagValue? other)
    {
        if (other is null || Entries.Count != other.Entries.Count)
        {
            return false;
        }

        for (var i = 0; i < Entries.Count; i++)
        {
            if (Entries[i].Key != other.Entries[i].Key || !Equals(Entries[i].Value, other.Entries[i].Value))
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var (key, item) in Entries)
        {
            hash.Add(key);
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}

/// <summary>A map with string keys, kept sorted by ordinal key so the canonical form does not depend on insertion order.</summary>
public sealed record MapValue : Value
{
    public MapValue(IEnumerable<KeyValuePair<string, Value>> entries)
    {
        var sorted = entries.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
        for (var i = 1; i < sorted.Length; i++)
        {
            if (sorted[i - 1].Key == sorted[i].Key)
            {
                throw new ArgumentException($"Duplicate map key \"{sorted[i].Key}\".", nameof(entries));
            }
        }

        Entries = sorted;
    }

    public static MapValue Empty { get; } = new([]);

    public IReadOnlyList<KeyValuePair<string, Value>> Entries { get; }

    public override FieldKind Kind => FieldKind.Map;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, (w, v) =>
    {
        w.WriteStartObject();
        var elementType = type?.Element;
        foreach (var (key, item) in ((MapValue)v).Entries)
        {
            w.WritePropertyName(key);
            item.Write(w, elementType);
        }

        w.WriteEndObject();
    }, this);

    public bool Equals(MapValue? other)
    {
        if (other is null || Entries.Count != other.Entries.Count)
        {
            return false;
        }

        for (var i = 0; i < Entries.Count; i++)
        {
            if (Entries[i].Key != other.Entries[i].Key || !Equals(Entries[i].Value, other.Entries[i].Value))
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var (key, item) in Entries)
        {
            hash.Add(key);
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}

/// <summary>An unordered collection, kept sorted by canonical text so two sets with the same members are equal.</summary>
public sealed record SetValue : Value
{
    public SetValue(IEnumerable<Value> items)
    {
        Items = items.OrderBy(static item => item.ToJson(), StringComparer.Ordinal).ToArray();
    }

    public static SetValue Empty { get; } = new([]);

    public IReadOnlyList<Value> Items { get; }

    public override FieldKind Kind => FieldKind.Set;

    public override void Write(Utf8JsonWriter writer, FieldType? type) => ValueJson.WriteTagged(writer, type, Kind, (w, v) =>
    {
        w.WriteStartArray();
        var elementType = type?.Element;
        foreach (var item in ((SetValue)v).Items)
        {
            item.Write(w, elementType);
        }

        w.WriteEndArray();
    }, this);

    public bool Equals(SetValue? other) => other is not null && ValueEquality.SequenceEquals(Items, other.Items);

    public override int GetHashCode() => ValueEquality.Hash(Items);
}

/// <summary>
/// A field this build has no schema for, kept as the exact JSON text it arrived in. Unknown
/// fields survive a round trip untouched, which is what lets a client one minor version behind join.
/// </summary>
public sealed record RawValue(string Json) : Value
{
    public override FieldKind Kind => FieldKind.Raw;

    public override void Write(Utf8JsonWriter writer, FieldType? type)
    {
        if (type is not null)
        {
            writer.WriteRawValue(Json);
            return;
        }

        writer.WriteStartObject();
        writer.WriteString("kind", "raw");
        writer.WritePropertyName("value");
        writer.WriteRawValue(Json);
        writer.WriteEndObject();
    }
}

internal static class ValueEquality
{
    public static bool SequenceEquals(IReadOnlyList<Value> left, IReadOnlyList<Value> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (!Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    public static int Hash(IReadOnlyList<Value> items)
    {
        var hash = new HashCode();
        foreach (var item in items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}
