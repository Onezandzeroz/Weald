using System.Globalization;
using System.Text;
using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Persistence;

/// <summary>
/// The canonical form of a world and its content hash. Entities and components are sorted by id,
/// fields by id, map keys and sets are ordered, floats print in shortest round-trip form, and layout,
/// timestamps and view state are left out. Two structures with equal values produce identical bytes,
/// so they hash equal, diff as text, and cache compiled code by hash.
/// </summary>
public static class WorldJson
{
    public const int FormatVersion = 0;

    public static string Serialize(World world) => Encoding.UTF8.GetString(SerializeToUtf8(world));

    public static byte[] SerializeToUtf8(World world)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, ValueJson.CanonicalWriterOptions()))
        {
            Write(writer, world);
        }

        return stream.ToArray();
    }

    public static void Write(Utf8JsonWriter writer, World world)
    {
        writer.WriteStartObject();
        writer.WriteNumber("format", FormatVersion);
        writer.WriteString("root", world.Root.ToString());
        if (!string.IsNullOrEmpty(world.Name))
        {
            writer.WriteString("name", world.Name);
        }

        writer.WritePropertyName("entities");
        writer.WriteStartArray();
        foreach (var entity in world.SessionEntities().OrderBy(static e => e.Id, ElementId.ComparerInstance))
        {
            writer.WriteStartObject();
            writer.WriteString("id", entity.Id.ToString());
            writer.WritePropertyName("fields");
            WriteFields(writer, entity.Fields, world.SchemaOf(entity.Id));
            writer.WriteEndObject();
        }

        writer.WriteEndArray();

        writer.WritePropertyName("components");
        writer.WriteStartArray();
        foreach (var component in world.SessionComponents().OrderBy(static c => c.Id, ElementId.ComparerInstance))
        {
            writer.WriteStartObject();
            writer.WriteString("id", component.Id.ToString());
            writer.WriteString("owner", component.Owner.ToString());
            writer.WriteString("schema", component.SchemaName);
            writer.WriteNumber("major", component.Major);
            writer.WriteNumber("minor", component.Minor);
            writer.WritePropertyName("fields");
            WriteFields(writer, component.Fields, component.Schema);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>An element's fields as the canonical document writes them; the content trie's leaves are built from the same bytes.</summary>
    internal static void WriteFields(Utf8JsonWriter writer, FieldSet fields, Schema? schema)
    {
        writer.WriteStartObject();
        foreach (var (id, value) in fields.Values)
        {
            writer.WritePropertyName(id.ToString(CultureInfo.InvariantCulture));
            var type = schema?.Field(id)?.Type;
            if (value is RawValue raw && type is null)
            {
                writer.WriteRawValue(raw.Json);
            }
            else
            {
                value.Write(writer, type);
            }
        }

        writer.WriteEndObject();
    }

    /// <summary>
    /// The content hash of the shared state: the root of the trie the world keeps over its entities and components,
    /// whose leaves are each element's part of this document. Drafts are not part of the shared world and do not enter it.
    /// </summary>
    public static ContentHash Hash(World world) => world.ContentHash;

    /// <summary>
    /// The digest of the canonical document itself. A record is identified by it, and a loaded world is checked by it:
    /// the world's content hash identifies the state, this one identifies the text.
    /// </summary>
    public static ContentHash DocumentHash(World world) => ContentHash.Of(SerializeToUtf8(world));

    public static Result<World> Parse(string json, SchemaRegistry? schemas = null, WorldPolicy? policy = null)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return Read(document.RootElement, schemas, policy);
        }
        catch (JsonException exception)
        {
            return Result<World>.Fail(new HearthError(ErrorCode.FormatError, $"Invalid JSON: {exception.Message}"));
        }
    }

    /// <summary>Reads a world from a parsed document. Unknown field ids and unknown schemas are preserved exactly.</summary>
    public static Result<World> Read(JsonElement root, SchemaRegistry? schemas = null, WorldPolicy? policy = null)
    {
        var world = World.Create(schemas, policy);
        var entitySchema = world.Schemas.Latest(EntitySchema.Name, 1)!;

        if (root.ValueKind != JsonValueKind.Object)
        {
            return Result<World>.Fail(new HearthError(ErrorCode.FormatError, "A world body is a JSON object."));
        }

        if (root.TryGetProperty("format", out var format) && (format.ValueKind != JsonValueKind.Number || !format.TryGetInt32(out var version) || version != FormatVersion))
        {
            return Result<World>.Fail(new HearthError(ErrorCode.EngineRangeRejected, $"This build reads format {FormatVersion}.", "format")
                .WithDetail("supported", FormatVersion.ToString()));
        }

        if (!root.TryGetProperty("entities", out var entities) || entities.ValueKind != JsonValueKind.Array)
        {
            return Result<World>.Fail(new HearthError(ErrorCode.FormatError, "A world body needs an \"entities\" array.", "entities"));
        }

        var rootId = ElementId.Empty;
        foreach (var element in entities.EnumerateArray())
        {
            var id = ReadId(element, "id");
            if (id.IsError)
            {
                return Result<World>.Fail(id.Error);
            }

            var fields = ReadFields(element, entitySchema, $"entities[{id.Value.ToShortString()}]");
            if (fields.IsError)
            {
                return Result<World>.Fail(fields.Error);
            }

            world.LoadEntity(id.Value, fields.Value);
            var parent = fields.Value.Get<RefValue>(EntitySchema.ParentField);
            if (parent is null || parent.IsNone)
            {
                rootId = id.Value;
            }
        }

        if (rootId.IsEmpty)
        {
            return Result<World>.Fail(new HearthError(ErrorCode.FormatError, "The world has no root entity: every entity needs a parent except one.", "entities"));
        }

        world.SetRoot(rootId);

        if (root.TryGetProperty("components", out var components))
        {
            if (components.ValueKind != JsonValueKind.Array)
            {
                return Result<World>.Fail(new HearthError(ErrorCode.FormatError, "\"components\" is an array.", "components"));
            }

            foreach (var element in components.EnumerateArray())
            {
                var id = ReadId(element, "id");
                var owner = ReadId(element, "owner");
                if (id.IsError)
                {
                    return Result<World>.Fail(id.Error);
                }

                if (owner.IsError)
                {
                    return Result<World>.Fail(owner.Error);
                }

                var schemaName = ReadText(element, "schema", $"components[{id.Value.ToShortString()}]");
                if (schemaName.IsError)
                {
                    return Result<World>.Fail(schemaName.Error);
                }

                var major = ReadInt(element, "major", $"components[{id.Value.ToShortString()}]");
                if (major.IsError)
                {
                    return Result<World>.Fail(major.Error);
                }

                var minor = 0;
                if (element.TryGetProperty("minor", out var minorElement))
                {
                    var readMinor = ReadInt(element, "minor", $"components[{id.Value.ToShortString()}]");
                    if (readMinor.IsError)
                    {
                        return Result<World>.Fail(readMinor.Error);
                    }

                    minor = readMinor.Value;
                }

                var schema = world.Schemas.Latest(schemaName.Value, major.Value);
                var fields = ReadFields(element, schema, $"components[{id.Value.ToShortString()}]");
                if (fields.IsError)
                {
                    return Result<World>.Fail(fields.Error);
                }

                world.LoadComponent(id.Value, owner.Value, schemaName.Value, major.Value, minor, fields.Value);
            }
        }

        if (root.TryGetProperty("name", out var name))
        {
            world.Name = name.GetString();
        }

        world.RebuildIndexes();
        return world;
    }

    private static Result<string> ReadText(JsonElement element, string property, string path)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return Result<string>.Fail(new HearthError(ErrorCode.FormatError, $"A component needs a \"{property}\" string.", $"{path}/{property}"));
        }

        return value.GetString()!;
    }

    private static Result<int> ReadInt(JsonElement element, string property, string path)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
        {
            return Result<int>.Fail(new HearthError(ErrorCode.FormatError, $"A component needs a whole-number \"{property}\".", $"{path}/{property}"));
        }

        return number;
    }

    private static Result<ElementId> ReadId(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String || !ElementId.TryParse(value.GetString(), out var id))
        {
            return Result<ElementId>.Fail(new HearthError(ErrorCode.FormatError, $"\"{property}\" must be a 32-character element id.", property));
        }

        return id;
    }

    private static Result<FieldSet> ReadFields(JsonElement element, Schema? schema, string path)
    {
        if (!element.TryGetProperty("fields", out var fieldsElement) || fieldsElement.ValueKind != JsonValueKind.Object)
        {
            return Result<FieldSet>.Fail(new HearthError(ErrorCode.FormatError, "A component needs a \"fields\" object.", $"{path}/fields"));
        }

        var fields = new Dictionary<int, Value>();
        foreach (var property in fieldsElement.EnumerateObject())
        {
            if (!int.TryParse(property.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var fieldId) || fieldId < 1)
            {
                return Result<FieldSet>.Fail(new HearthError(ErrorCode.FormatError, $"Field key \"{property.Name}\" is not a positive integer.", $"{path}/fields/{property.Name}"));
            }

            var field = schema?.Field(fieldId);
            if (field is null)
            {
                // Unknown field or unknown schema: keep the exact text so it is written back untouched.
                fields[fieldId] = new RawValue(property.Value.GetRawText());
                continue;
            }

            var read = ValueJson.Read(property.Value, field.Type, $"{path}/{field.Name}");
            if (read.IsError)
            {
                return Result<FieldSet>.Fail(read.Error);
            }

            fields[fieldId] = read.Value;
        }

        return new FieldSet(fields);
    }
}
