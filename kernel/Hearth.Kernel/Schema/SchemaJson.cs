using System.Text.Json;
using System.Text.Json.Nodes;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>
/// Reads and writes the JSON document form of a schema. The writer is canonical: a fixed key order,
/// fields sorted by id, reserved ids sorted. The reader accepts any key order and enforces the same
/// rules as the meta-schema in <c>specs/entity-schema/schema.meta.json</c>, which exists for tools
/// that never link the kernel. The vectors under <c>specs/entity-schema/vectors</c> check that the two agree.
/// </summary>
public static class SchemaJson
{
    public static string Serialize(Schema schema) => System.Text.Encoding.UTF8.GetString(SerializeToUtf8(schema));

    public static byte[] SerializeToUtf8(Schema schema)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, ValueJson.CanonicalWriterOptions()))
        {
            Write(schema, writer);
        }

        return stream.ToArray();
    }

    public static void Write(Schema schema, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteString("name", schema.Name);
        writer.WriteNumber("major", schema.Major);
        writer.WriteNumber("minor", schema.Minor);
        if (schema.Description is not null)
        {
            writer.WriteString("description", schema.Description);
        }

        writer.WritePropertyName("fields");
        writer.WriteStartArray();
        foreach (var field in schema.Fields.OrderBy(static f => f.Id))
        {
            writer.WriteStartObject();
            writer.WriteNumber("id", field.Id);
            writer.WriteString("name", field.Name);
            writer.WriteString("type", field.Type.ToCanonicalString());
            if (field.Default is not null)
            {
                writer.WritePropertyName("default");
                field.Default.Write(writer, field.Type);
            }

            if (field.Replication != ReplicationPolicy.None)
            {
                writer.WriteString("replication", ReplicationText(field.Replication));
            }

            if (field.Unit is not null)
            {
                writer.WriteString("unit", field.Unit);
            }

            if (field.Hint is not null)
            {
                writer.WriteString("hint", field.Hint);
            }

            if (field.MaxElements is { } maxElements)
            {
                writer.WriteNumber("maxElements", maxElements);
            }

            if (field.MaxBytes is { } maxBytes)
            {
                writer.WriteNumber("maxBytes", maxBytes);
            }

            if (field.Relation is { } relation)
            {
                writer.WritePropertyName("relation");
                writer.WriteStartObject();
                writer.WriteString("kind", Lower(relation.Kind.ToString()));
                writer.WriteString("cardinality", Lower(relation.Cardinality.ToString()));
                writer.WriteString("onRemoved", Lower(relation.OnRemoved.ToString()));
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();

        if (schema.Reserved.Count > 0)
        {
            writer.WritePropertyName("reserved");
            writer.WriteStartArray();
            foreach (var id in schema.Reserved.Order())
            {
                writer.WriteNumberValue(id);
            }

            writer.WriteEndArray();
        }

        WritePorts(writer, "events", schema.Events);
        WritePorts(writer, "actions", schema.Actions);
        WriteStrings(writer, "needs", schema.Needs);
        WriteStrings(writer, "implements", schema.Implements);
        WriteStrings(writer, "affordances", schema.Affordances);
        writer.WriteEndObject();
    }

    private static string Lower(string text) => text.ToLowerInvariant();

    private static void WritePorts(Utf8JsonWriter writer, string name, IReadOnlyList<PortDef> ports)
    {
        if (ports.Count == 0)
        {
            return;
        }

        writer.WritePropertyName(name);
        writer.WriteStartArray();
        foreach (var port in ports.OrderBy(static p => p.Id))
        {
            writer.WriteStartObject();
            writer.WriteNumber("id", port.Id);
            writer.WriteString("name", port.Name);
            if (port.Params.Count > 0)
            {
                writer.WritePropertyName("params");
                writer.WriteStartObject();
                foreach (var (key, value) in port.Params.OrderBy(static p => p.Key, StringComparer.Ordinal))
                {
                    writer.WriteString(key, value);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteStrings(Utf8JsonWriter writer, string name, IReadOnlyList<string> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        writer.WritePropertyName(name);
        writer.WriteStartArray();
        foreach (var item in items)
        {
            writer.WriteStringValue(item);
        }

        writer.WriteEndArray();
    }

    public static string ReplicationText(ReplicationPolicy policy) => policy switch
    {
        ReplicationPolicy.None => "none",
        ReplicationPolicy.Lww => "lww",
        ReplicationPolicy.Keeper => "keeper",
        ReplicationPolicy.Append => "append",
        ReplicationPolicy.Sequence => "sequence",
        ReplicationPolicy.Stream => "stream",
        _ => throw new ArgumentOutOfRangeException(nameof(policy)),
    };

    public static Result<Schema> Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return Read(document.RootElement);
        }
        catch (JsonException exception)
        {
            return new HearthError(ErrorCode.FormatError, $"Invalid JSON: {exception.Message}");
        }
    }

    /// <summary>Reads a schema from a parsed document. Every failure is a <see cref="ErrorCode.SchemaViolation"/> with a path.</summary>
    public static Result<Schema> Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return Fail("A schema is a JSON object.", null);
        }

        if (!TryReadString(root, "name", out var name, out var nameError, required: true))
        {
            return Fail(nameError, "name");
        }

        if (!Schema.NamePattern.IsMatch(name!))
        {
            return Fail($"Schema name \"{name}\" must be dotted with lowercase-leading segments, such as core.transform.", "name");
        }

        if (!TryReadInt(root, "major", out var major, out var majorError, required: true))
        {
            return Fail(majorError, "major");
        }

        if (!TryReadInt(root, "minor", out var minor, out var minorError, required: true))
        {
            return Fail(minorError, "minor");
        }

        TryReadString(root, "description", out var description, out _, required: false);

        var fields = new List<FieldDef>();
        if (root.TryGetProperty("fields", out var fieldsElement) && fieldsElement.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var fieldElement in fieldsElement.EnumerateArray())
            {
                var field = ReadField(fieldElement, $"fields[{index}]");
                if (field.IsError)
                {
                    return Result<Schema>.Fail(field.Error);
                }

                fields.Add(field.Value);
                index++;
            }        }
        else
        {
            return Fail("A schema needs a \"fields\" array.", "fields");
        }

        var reserved = new List<int>();
        if (root.TryGetProperty("reserved", out var reservedElement) && reservedElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var idElement in reservedElement.EnumerateArray())
            {
                if (idElement.ValueKind != JsonValueKind.Number || !idElement.TryGetInt32(out var id))
                {
                    return Fail("Reserved ids are integers.", "reserved");
                }

                reserved.Add(id);
            }
        }

        var events = ReadPorts(root, "events");
        if (events.IsError)
        {
            return Result<Schema>.Fail(events.Error);
        }

        var actions = ReadPorts(root, "actions");
        if (actions.IsError)
        {
            return Result<Schema>.Fail(actions.Error);
        }

        foreach (var listName in new[] { "needs", "implements", "affordances" })
        {
            var list = ReadStringArray(root, listName);
            if (list.IsError)
            {
                return Result<Schema>.Fail(list.Error);
            }
        }

        // The model is canonical on construction: a schema read from a shuffled document equals its sorted twin.
        var schema = new Schema
        {
            Name = name!,
            Major = major,
            Minor = minor,
            Description = description,
            Fields = fields.OrderBy(static f => f.Id).ToArray(),
            Reserved = reserved.Order().ToArray(),
            Events = events.Value.OrderBy(static p => p.Id).ToArray(),
            Actions = actions.Value.OrderBy(static p => p.Id).ToArray(),
            Needs = ReadStringArray(root, "needs").Value,
            Implements = ReadStringArray(root, "implements").Value,
            Affordances = ReadStringArray(root, "affordances").Value,
        };

        var valid = SchemaRules.Validate(schema);
        return valid.IsError ? Result<Schema>.Fail(valid.Error!) : schema;
    }

    private static Result<Schema> Fail(string? message, string? path) =>
        new HearthError(ErrorCode.SchemaViolation, message ?? "Malformed schema.", path);

    private static Result<FieldDef> ReadField(JsonElement element, string path)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return new HearthError(ErrorCode.SchemaViolation, "A field is a JSON object.", path);
        }

        if (!TryReadInt(element, "id", out var id, out var idError, required: true))
        {
            return new HearthError(ErrorCode.SchemaViolation, idError!, $"{path}/id");
        }

        // From here the path names the field by its stable id, not its position in the document.
        path = $"fields[{id}]";
        if (!TryReadString(element, "name", out var name, out var nameError, required: true))
        {
            return new HearthError(ErrorCode.SchemaViolation, nameError!, $"{path}/name");
        }

        if (!TryReadString(element, "type", out var typeText, out var typeError, required: true))
        {
            return new HearthError(ErrorCode.SchemaViolation, typeError!, $"{path}/type");
        }

        if (!FieldType.TryParse(typeText!, out var type, out var parseError))
        {
            return new HearthError(ErrorCode.SchemaViolation, parseError, $"{path}/type");
        }

        Value? defaultValue = null;
        if (element.TryGetProperty("default", out var defaultElement))
        {
            // A default that does not fit its type is a validation failure, never a format error: the
            // document is well formed, the value is wrong for the field.
            var read = ValueJson.Read(defaultElement, type, $"{path}/default");
            if (read.IsError)
            {
                return Result<FieldDef>.Fail(new HearthError(ErrorCode.ValidationFailed, read.Error.Message, read.Error.Path)
                    .WithDetail("expected", type.ToCanonicalString())
                    .WithDetail("actual", ValueJson.ToCompactJson(System.Text.Json.Nodes.JsonNode.Parse(defaultElement.GetRawText())!)));
            }

            var check = ValueChecks.Validate(type, read.Value, $"{path}/default");
            if (check.IsError)
            {
                return Result<FieldDef>.Fail(check.Error);
            }

            defaultValue = read.Value;
        }

        var replication = ReplicationPolicy.None;
        if (element.TryGetProperty("replication", out var replicationElement))
        {
            if (replicationElement.ValueKind != JsonValueKind.String || !TryParseReplication(replicationElement.GetString()!, out replication))
            {
                return new HearthError(ErrorCode.SchemaViolation, "Replication is one of none, lww, keeper, append, sequence, stream.", $"{path}/replication");
            }
        }

        RelationDecl? relation = null;
        if (element.TryGetProperty("relation", out var relationElement))
        {
            if (relationElement.ValueKind != JsonValueKind.Object
                || !TryReadString(relationElement, "kind", out var kindText, out _, required: true)
                || !TryReadString(relationElement, "cardinality", out var cardinalityText, out _, required: true)
                || !TryReadString(relationElement, "onRemoved", out var onRemovedText, out _, required: true)
                || !Enum.TryParse<RelationKind>(kindText, true, out var kind)
                || !Enum.TryParse<Cardinality>(cardinalityText, true, out var cardinality)
                || !Enum.TryParse<OnTargetRemoved>(onRemovedText, true, out var onRemoved))
            {
                return new HearthError(ErrorCode.SchemaViolation, "A relation declares kind, cardinality and onRemoved.", $"{path}/relation");
            }

            relation = new RelationDecl(kind, cardinality, onRemoved);
        }

        TryReadString(element, "unit", out var unit, out _, required: false);
        TryReadString(element, "hint", out var hint, out _, required: false);

        int? maxElements = null;
        if (element.TryGetProperty("maxElements", out var maxElementsElement))
        {
            if (maxElementsElement.ValueKind != JsonValueKind.Number || !maxElementsElement.TryGetInt32(out var most) || most < 1)
            {
                return new HearthError(ErrorCode.SchemaViolation, "maxElements is a whole number of one or more.", $"{path}/maxElements");
            }

            maxElements = most;
        }

        long? maxBytes = null;
        if (element.TryGetProperty("maxBytes", out var maxBytesElement))
        {
            if (maxBytesElement.ValueKind != JsonValueKind.Number || !maxBytesElement.TryGetInt64(out var bytes) || bytes < 1)
            {
                return new HearthError(ErrorCode.SchemaViolation, "maxBytes is a whole number of one or more.", $"{path}/maxBytes");
            }

            maxBytes = bytes;
        }

        return new FieldDef
        {
            Id = id,
            Name = name!,
            Type = type,
            Default = defaultValue,
            Replication = replication,
            Unit = unit,
            Hint = hint,
            Relation = relation,
            MaxElements = maxElements,
            MaxBytes = maxBytes,
        };
    }

    private static bool TryParseReplication(string text, out ReplicationPolicy policy)
    {
        policy = text switch
        {
            "none" => ReplicationPolicy.None,
            "lww" => ReplicationPolicy.Lww,
            "keeper" => ReplicationPolicy.Keeper,
            "append" => ReplicationPolicy.Append,
            "sequence" => ReplicationPolicy.Sequence,
            "stream" => ReplicationPolicy.Stream,
            _ => ReplicationPolicy.None,
        };
        return text is "none" or "lww" or "keeper" or "append" or "sequence" or "stream";
    }

    private static Result<List<PortDef>> ReadPorts(JsonElement root, string name)
    {
        var ports = new List<PortDef>();
        if (!root.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return ports;
        }

        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var path = $"{name}[{index}]";
            if (element.ValueKind != JsonValueKind.Object)
            {
                return Result<List<PortDef>>.Fail(new HearthError(ErrorCode.SchemaViolation, "A port is a JSON object.", path));
            }

            if (!TryReadInt(element, "id", out var id, out var idError, required: true))
            {
                return Result<List<PortDef>>.Fail(new HearthError(ErrorCode.SchemaViolation, idError!, $"{path}/id"));
            }

            if (!TryReadString(element, "name", out var portName, out var nameError, required: true))
            {
                return Result<List<PortDef>>.Fail(new HearthError(ErrorCode.SchemaViolation, nameError!, $"{path}/name"));
            }

            var parameters = new Dictionary<string, string>();
            if (element.TryGetProperty("params", out var paramsElement) && paramsElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in paramsElement.EnumerateObject())
                {
                    if (property.Value.ValueKind != JsonValueKind.String)
                    {
                        return Result<List<PortDef>>.Fail(new HearthError(ErrorCode.SchemaViolation, $"Parameter \"{property.Name}\" must name a type.", $"{path}/params/{property.Name}"));
                    }

                    parameters[property.Name] = property.Value.GetString()!;
                }
            }

            ports.Add(new PortDef { Id = id, Name = portName!, Params = parameters });
            index++;
        }

        return ports;
    }

    private static Result<List<string>> ReadStringArray(JsonElement root, string name)
    {
        var items = new List<string>();
        if (!root.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return items;
        }

        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                return Result<List<string>>.Fail(new HearthError(ErrorCode.SchemaViolation, "Expected a string.", $"{name}[{index}]"));
            }

            items.Add(element.GetString()!);
            index++;
        }

        return items;
    }

    private static bool TryReadString(JsonElement obj, string name, out string? value, out string? error, bool required)
    {
        value = null;
        error = null;
        if (!obj.TryGetProperty(name, out var property))
        {
            if (required)
            {
                error = $"\"{name}\" is required.";
                return false;
            }

            return true;
        }

        if (property.ValueKind != JsonValueKind.String)
        {
            error = $"\"{name}\" must be a string.";
            return false;
        }

        value = property.GetString();
        return true;
    }

    private static bool TryReadInt(JsonElement obj, string name, out int value, out string? error, bool required)
    {
        value = 0;
        error = null;
        if (!obj.TryGetProperty(name, out var property))
        {
            if (required)
            {
                error = $"\"{name}\" is required.";
                return false;
            }

            return true;
        }

        if (property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out value))
        {
            error = $"\"{name}\" must be an integer.";
            return false;
        }

        return true;
    }
}
