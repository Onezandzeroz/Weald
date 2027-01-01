using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;

namespace Hearth.Kernel.Values;

/// <summary>
/// The canonical JSON form of a value. Numbers print in the shortest form that round-trips, map keys
/// and sets are sorted, negative zero prints as zero, non-finite floats print as the strings
/// <c>NaN</c>, <c>Infinity</c> and <c>-Infinity</c>, and only quotes, backslashes and control
/// characters are escaped. Two equal values always produce the same bytes on every machine.
/// </summary>
public static class ValueJson
{
    public const string KindProperty = "kind";

    public const string ValueProperty = "value";

    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Serialize(Value value, FieldType? type)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            value.Write(writer, type);
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    public static void Serialize(Value value, FieldType? type, Stream stream)
    {
        using var writer = new Utf8JsonWriter(stream, WriterOptions);
        value.Write(writer, type);
        writer.Flush();
    }

    public static byte[] SerializeToUtf8(Value value, FieldType? type)
    {
        using var stream = new MemoryStream();
        Serialize(value, type, stream);
        return stream.ToArray();
    }

    /// <summary>Writes the options every canonical writer in the kernel shares.</summary>
    public static JsonWriterOptions CanonicalWriterOptions() => new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static void WriteFloat(Utf8JsonWriter writer, double value)
    {
        if (double.IsNaN(value))
        {
            writer.WriteStringValue("NaN");
        }
        else if (double.IsPositiveInfinity(value))
        {
            writer.WriteStringValue("Infinity");
        }
        else if (double.IsNegativeInfinity(value))
        {
            writer.WriteStringValue("-Infinity");
        }
        else
        {
            writer.WriteNumberValue(value);
        }
    }

    internal static void WriteTagged(Utf8JsonWriter writer, FieldType? type, FieldKind kind, Action<Utf8JsonWriter, Value> bare, Value self)
    {
        if (type is not null)
        {
            bare(writer, self);
            return;
        }

        writer.WriteStartObject();
        writer.WriteString(KindProperty, KindName(kind));
        writer.WritePropertyName(ValueProperty);
        bare(writer, self);
        writer.WriteEndObject();
    }

    public static string KindName(FieldKind kind) => kind switch
    {
        FieldKind.Bool => "bool",
        FieldKind.Int => "int",
        FieldKind.Float => "float",
        FieldKind.String => "string",
        FieldKind.Enum => "enum",
        FieldKind.Color => "color",
        FieldKind.Vector => "vector",
        FieldKind.Quaternion => "quaternion",
        FieldKind.Duration => "duration",
        FieldKind.Angle => "angle",
        FieldKind.Time => "time",
        FieldKind.Asset => "asset",
        FieldKind.Ref => "ref",
        FieldKind.List => "list",
        FieldKind.Map => "map",
        FieldKind.Set => "set",
        FieldKind.Array => "array",
        FieldKind.Bag => "bag",
        _ => "raw",
    };

    private static FieldKind KindFromName(string name) => name switch
    {
        "bool" => FieldKind.Bool,
        "int" => FieldKind.Int,
        "float" => FieldKind.Float,
        "string" => FieldKind.String,
        "enum" => FieldKind.Enum,
        "color" => FieldKind.Color,
        "vector" => FieldKind.Vector,
        "quaternion" => FieldKind.Quaternion,
        "duration" => FieldKind.Duration,
        "angle" => FieldKind.Angle,
        "time" => FieldKind.Time,
        "asset" => FieldKind.Asset,
        "ref" => FieldKind.Ref,
        "list" => FieldKind.List,
        "map" => FieldKind.Map,
        "set" => FieldKind.Set,
        "array" => FieldKind.Array,
        "bag" => FieldKind.Bag,
        "raw" => FieldKind.Raw,
        _ => throw new FormatException($"Unknown value kind \"{name}\"."),
    };

    /// <summary>Parses JSON text into a value. With a type the form is bare; without one it must be tagged.</summary>
    public static Result<Value> Parse(string json, FieldType? type)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return Read(document.RootElement, type);
        }
        catch (JsonException exception)
        {
            return new HearthError(ErrorCode.FormatError, $"Invalid JSON: {exception.Message}");
        }
    }

    /// <summary>Reads a value from a parsed document element. Errors carry paths relative to <paramref name="path"/>.</summary>
    public static Result<Value> Read(JsonElement element, FieldType? type, string path = "")
    {
        if (type is null)
        {
            return ReadTagged(element);
        }

        return ReadBare(element, type, path);
    }

    private static Result<Value> ReadTagged(JsonElement element)
    {
        HearthError Fail(string message) => new(ErrorCode.FormatError, message);
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(KindProperty, out var kindElement) || !element.TryGetProperty(ValueProperty, out var inner))
        {
            return Fail($"Expected a tagged value object with \"{KindProperty}\" and \"{ValueProperty}\".");
        }

        if (kindElement.ValueKind != JsonValueKind.String)
        {
            return Fail($"\"{KindProperty}\" must be a string.");
        }

        FieldKind kind;
        try
        {
            kind = KindFromName(kindElement.GetString()!);
        }
        catch (FormatException exception)
        {
            return new HearthError(ErrorCode.FormatError, exception.Message);
        }

        var type = new FieldType { Kind = kind };
        return ReadBare(inner, type, string.Empty);
    }

    private static Result<Value> ReadBare(JsonElement element, FieldType type, string path)
    {
        HearthError Fail(string message) => new(ErrorCode.FormatError, message, path);
        var number = ReadNumber(element);
        switch (type.Kind)
        {
            case FieldKind.Bool:
                return element.ValueKind switch
                {
                    JsonValueKind.True => new BoolValue(true),
                    JsonValueKind.False => new BoolValue(false),
                    _ => Fail("Expected true or false."),
                };
            case FieldKind.Int:
                if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var integer))
                {
                    return new IntValue(integer);
                }

                return Fail("Expected an integer.");
            case FieldKind.Float:
            case FieldKind.Duration:
            case FieldKind.Angle:
            case FieldKind.Time:
                if (number is { } d)
                {
                    return type.Kind switch
                    {
                        FieldKind.Duration => new DurationValue(d),
                        FieldKind.Angle => new AngleValue(d),
                        FieldKind.Time => new TimeValue(d),
                        _ => new FloatValue(d),
                    };
                }

                return Fail("Expected a number.");
            case FieldKind.String:
                return element.ValueKind == JsonValueKind.String ? new StringValue(element.GetString()!) : Fail("Expected a string.");
            case FieldKind.Enum:
                return element.ValueKind == JsonValueKind.String ? new EnumValue(element.GetString()!) : Fail("Expected an enum member name.");
            case FieldKind.Color:
            {
                if (!TryReadVector(element, 4, out var parts, out var error))
                {
                    return Fail($"Expected a colour as {error}");
                }

                return new ColorValue(parts[0], parts[1], parts[2], parts[3]);
            }

            case FieldKind.Vector:
            {
                if (!TryReadVector(element, 3, out var parts, out var error))
                {
                    return Fail($"Expected a vector as {error}");
                }

                return new VectorValue(parts[0], parts[1], parts[2]);
            }

            case FieldKind.Quaternion:
            {
                if (!TryReadVector(element, 4, out var parts, out var error))
                {
                    return Fail($"Expected a quaternion as {error}");
                }

                return new QuaternionValue(parts[0], parts[1], parts[2], parts[3]);
            }

            case FieldKind.Asset:
                if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("hash", out var hashElement) || !element.TryGetProperty("format", out var formatElement))
                {
                    return Fail("Expected an object with \"hash\" and \"format\".");
                }

                if (hashElement.ValueKind != JsonValueKind.String || !ContentHash.TryParse(hashElement.GetString(), out var hash) || hash.IsEmpty)
                {
                    return Fail("\"hash\" must be 64 hexadecimal characters.");
                }

                if (formatElement.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(formatElement.GetString()))
                {
                    return Fail("\"format\" must be a non-empty string.");
                }

                return new AssetValue(hash, formatElement.GetString()!);
            case FieldKind.Ref:
                if (element.ValueKind == JsonValueKind.Null)
                {
                    return RefValue.None;
                }

                if (element.ValueKind == JsonValueKind.String && ElementId.TryParse(element.GetString(), out var target))
                {
                    return new RefValue(target);
                }

                return Fail("Expected null or a 32-character element id.");
            case FieldKind.List:
            case FieldKind.Array:
            {
                if (element.ValueKind != JsonValueKind.Array)
                {
                    return Fail("Expected an array.");
                }

                var items = new List<Value>();
                var index = 0;
                foreach (var item in element.EnumerateArray())
                {
                    var read = ReadItem(item, type.Element, $"{path}[{index}]");
                    if (read.IsError)
                    {
                        return read;
                    }

                    items.Add(read.Value);
                    index++;
                }

                return type.Kind == FieldKind.Array ? new ArrayValue(items) : new ListValue(items);
            }

            case FieldKind.Set:
            {
                if (element.ValueKind != JsonValueKind.Array)
                {
                    return Fail("Expected an array.");
                }

                var items = new List<Value>();
                foreach (var item in element.EnumerateArray())
                {
                    var read = ReadItem(item, type.Element, path);
                    if (read.IsError)
                    {
                        return read;
                    }

                    items.Add(read.Value);
                }

                return new SetValue(items);
            }

            case FieldKind.Map:
            case FieldKind.Bag:
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    return Fail("Expected an object.");
                }

                if (type.Key is not null && type.Key.Kind != FieldKind.String)
                {
                    return Fail("Map keys must be strings in format version 0.");
                }

                var entries = new List<KeyValuePair<string, Value>>();
                foreach (var property in element.EnumerateObject())
                {
                    var read = ReadItem(property.Value, type.Element, $"{path}.{property.Name}");
                    if (read.IsError)
                    {
                        return read;
                    }

                    entries.Add(new KeyValuePair<string, Value>(property.Name, read.Value));
                }

                return type.Kind == FieldKind.Bag ? new BagValue(entries) : new MapValue(entries);
            }

            case FieldKind.Raw:
                return new RawValue(element.GetRawText());
            default:
                return Fail($"Unsupported kind {type.Kind}.");
        }
    }

    /// <summary>Reads a collection item: bare when the element type is known, tagged when it is not.</summary>
    private static Result<Value> ReadItem(JsonElement element, FieldType? elementType, string path) =>
        elementType is null ? ReadTagged(element) : ReadBare(element, elementType, path);

    private static double? ReadNumber(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            return element.GetDouble();
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            switch (element.GetString())
            {
                case "NaN": return double.NaN;
                case "Infinity": return double.PositiveInfinity;
                case "-Infinity": return double.NegativeInfinity;
                default: return null;
            }
        }

        return null;
    }

    private static bool TryReadVector(JsonElement element, int count, out double[] parts, out string error)
    {
        parts = [];
        error = string.Empty;
        if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() != count)
        {
            error = $"Expected an array of {count} numbers.";
            return false;
        }

        parts = new double[count];
        var index = 0;
        foreach (var item in element.EnumerateArray())
        {
            if (ReadNumber(item) is not { } part)
            {
                error = $"Expected a number at [{index}].";
                return false;
            }

            parts[index++] = part;
        }

        return true;
    }

    /// <summary>Reads any JSON into the tagged form, used by Threshold to pass values to agents.</summary>
    public static Result<Value> ReadAny(JsonElement element)
    {
        try
        {
            return new RawValue(element.GetRawText());
        }
        catch (InvalidOperationException exception)
        {
            return new HearthError(ErrorCode.FormatError, exception.Message);
        }
    }

    /// <summary>Formats a double the way canonical JSON does, for callers outside the writer.</summary>
    public static string FormatDouble(double value) => value switch
    {
        double.NaN => "NaN",
        double.PositiveInfinity => "Infinity",
        double.NegativeInfinity => "-Infinity",
        _ => value.ToString("R", CultureInfo.InvariantCulture),
    };

    private static readonly JsonSerializerOptions SerializerOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Converts a JSON node tree to a compact string.</summary>
    public static string ToCompactJson(JsonNode node) => node.ToJsonString(SerializerOptions);
}
