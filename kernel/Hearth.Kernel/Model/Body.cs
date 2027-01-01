using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// One element of a Prototype's body as data. <see cref="Source"/> is the entity the element was read from in the
/// Prototype, or the override that added it, and it is what an instance's copy takes its id from: the copy keeps
/// its entity while its source lives, wherever in the body it moves.
/// </summary>
public sealed class BodyElement
{
    public required ElementId Source { get; init; }

    public required string Name { get; set; }

    /// <summary>The entity's own fields, other than the three the tree keeps: its parent, its children and its components.</summary>
    public required Dictionary<int, Value> Fields { get; init; }

    public required List<BodyPart> Components { get; init; }

    public List<BodyElement> Children { get; } = [];

    /// <summary>Its path from the body's root, set by <see cref="Body.Repath"/>. The root's is empty.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>The entity fields an override sets, which an instance takes whatever else has moved them.</summary>
    public HashSet<int> Overridden { get; } = [];

    /// <summary>Carries an instance of another Prototype: it is placed whole, and what hangs under it is not this body's.</summary>
    public bool IsInstance => Components.Any(static part => part.SchemaName == InstanceSchema.Name);
}

/// <summary>A component of a body element as data, with the component it was read from.</summary>
public sealed class BodyPart
{
    public required ElementId Source { get; init; }

    public required string SchemaName { get; init; }

    public required int Major { get; init; }

    public required Dictionary<int, Value> Fields { get; init; }

    /// <summary>The schema this build reads the component with, or null when it is dormant.</summary>
    public Schema? Schema { get; set; }

    /// <summary>The fields an override sets, which an instance takes whatever else has moved them.</summary>
    public HashSet<int> Overridden { get; } = [];
}

/// <summary>A Prototype's body as data: the tree an instance materialises, and the text a pinned instance keeps.</summary>
public static class Body
{
    /// <summary>
    /// The fields the tree keeps and the marks an instance leaves on what it materialised. A Prototype inside an
    /// instance is a body like any other: the outer instance's marks are no part of what it defines.
    /// </summary>
    private static readonly HashSet<int> TreeFields =
    [
        EntitySchema.ParentField, EntitySchema.ChildrenField, EntitySchema.ComponentsField, EntitySchema.BodyPathField, EntitySchema.InstanceOfField,
    ];

    /// <summary>
    /// Reads the shared state under an entity as a body. The root's <c>core.prototype</c> is read with it, so a
    /// snapshot keeps the Prototype's sockets; an instance does not copy that mark onto itself.
    /// </summary>
    public static Result<BodyElement> Read(World world, ElementId root)
    {
        if (world.GetEntity(root) is not { } entity)
        {
            return new HearthError(ErrorCode.NotFound, $"No entity {root.ToShortString()} to read a body from.", "prototype");
        }

        return ReadElement(world, entity);
    }

    private static BodyElement ReadElement(World world, Entity entity)
    {
        var fields = new Dictionary<int, Value>();
        foreach (var (id, value) in entity.Fields.Values)
        {
            if (!TreeFields.Contains(id))
            {
                fields[id] = value;
            }
        }

        var components = new List<BodyPart>();
        foreach (var id in entity.Components)
        {
            if (world.BornIn(id).IsDraft || world.GetComponent(id) is not { } component)
            {
                continue;
            }

            components.Add(new BodyPart
            {
                Source = id,
                SchemaName = component.SchemaName,
                Major = component.Major,
                Fields = new Dictionary<int, Value>(component.Fields.Values),
                Schema = component.Schema,
            });
        }

        var element = new BodyElement { Source = entity.Id, Name = entity.Name, Fields = fields, Components = components };
        if (!element.IsInstance)
        {
            foreach (var id in entity.Children)
            {
                // A variant is the Prototype's own, not its body's, and nothing hangs under it.
                if (!world.BornIn(id).IsDraft && world.GetEntity(id) is { } child && !Prototypes.IsVariant(world, child.Id))
                {
                    element.Children.Add(ReadElement(world, child));
                }
            }
        }

        return element;
    }

    /// <summary>Gives every element its path from the root.</summary>
    public static void Repath(BodyElement root)
    {
        root.Path = string.Empty;
        Repath(root, root.Children);
    }

    private static void Repath(BodyElement parent, List<BodyElement> children)
    {
        foreach (var child in children)
        {
            var segment = Segment(child, children);
            child.Path = parent.Path.Length == 0 ? segment : parent.Path + "/" + segment;
            Repath(child, child.Children);
        }
    }

    /// <summary>
    /// How an element is named among its siblings: its name; with six characters of its source when a sibling
    /// shares the name, or on its own when it has none. Those six follow the element, so a path survives other
    /// siblings coming and going.
    /// </summary>
    public static string Segment(BodyElement element, IReadOnlyList<BodyElement> siblings)
    {
        var tail = element.Source.ToString()[^6..];
        if (element.Name.Length == 0)
        {
            return "@" + tail;
        }

        foreach (var other in siblings)
        {
            if (!ReferenceEquals(other, element) && other.Name == element.Name)
            {
                return element.Name + "#" + tail;
            }
        }

        return element.Name;
    }

    /// <summary>The element at a path, or null.</summary>
    public static BodyElement? Find(BodyElement root, string path)
    {
        if (root.Path == path)
        {
            return root;
        }

        foreach (var child in root.Children)
        {
            if (Find(child, path) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>The element holding the one at a path, or null when the path is the root's or is nowhere.</summary>
    public static BodyElement? ParentOf(BodyElement root, string path)
    {
        if (path.Length == 0)
        {
            return null;
        }

        var slash = path.LastIndexOf('/');
        return Find(root, slash < 0 ? string.Empty : path[..slash]);
    }

    /// <summary>True when the second element is the first or hangs under it.</summary>
    public static bool Contains(BodyElement element, BodyElement candidate)
    {
        return ReferenceEquals(element, candidate) || element.Children.Any(child => Contains(child, candidate));
    }

    /// <summary>The body as compact text: every value in its tagged form, so the text explains itself and needs no schema to be read back.</summary>
    public static string Write(BodyElement root)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, ValueJson.CanonicalWriterOptions()))
        {
            WriteElement(writer, root);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>The body's hash: what a Prototype is, with a version label, and what a pinned instance names.</summary>
    public static ContentHash Hash(BodyElement root) => ContentHash.Of(Write(root));

    private static void WriteElement(Utf8JsonWriter writer, BodyElement element)
    {
        writer.WriteStartObject();
        writer.WriteString("i", element.Source.ToString());
        writer.WriteString("n", element.Name);
        writer.WritePropertyName("f");
        WriteFields(writer, element.Fields);
        writer.WritePropertyName("c");
        writer.WriteStartArray();
        foreach (var part in element.Components)
        {
            writer.WriteStartObject();
            writer.WriteString("i", part.Source.ToString());
            writer.WriteString("s", part.SchemaName);
            writer.WriteNumber("m", part.Major);
            writer.WritePropertyName("f");
            WriteFields(writer, part.Fields);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WritePropertyName("k");
        writer.WriteStartArray();
        foreach (var child in element.Children)
        {
            WriteElement(writer, child);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteFields(Utf8JsonWriter writer, Dictionary<int, Value> fields)
    {
        writer.WriteStartObject();
        foreach (var (id, value) in fields.OrderBy(static pair => pair.Key, Comparer<int>.Default))
        {
            writer.WritePropertyName(id.ToString(CultureInfo.InvariantCulture));
            value.Write(writer, null);
        }

        writer.WriteEndObject();
    }

    /// <summary>Reads a body from the text <see cref="Write"/> made. Each part's schema is looked up, or left null when dormant.</summary>
    public static Result<BodyElement> Parse(string text, SchemaRegistry schemas)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new HearthError(ErrorCode.FormatError, "A body is a JSON object.", "snapshot");
            }

            return ReadJson(document.RootElement, string.Empty, schemas);
        }
        catch (JsonException exception)
        {
            return new HearthError(ErrorCode.FormatError, $"Invalid JSON: {exception.Message}", "snapshot");
        }
        catch (InvalidOperationException)
        {
            return new HearthError(ErrorCode.FormatError, "A body needs \"i\", \"n\", \"f\", \"c\" and \"k\".", "snapshot");
        }
    }

    private static Result<BodyElement> ReadJson(JsonElement json, string path, SchemaRegistry schemas)
    {
        var fields = new Dictionary<int, Value>();
        var readFields = ReadFields(json.GetProperty("f"), fields, path);
        if (readFields.IsError)
        {
            return Result<BodyElement>.Fail(readFields.Error!);
        }

        var components = new List<BodyPart>();
        var index = 0;
        foreach (var part in json.GetProperty("c").EnumerateArray())
        {
            var partFields = new Dictionary<int, Value>();
            var readPart = ReadFields(part.GetProperty("f"), partFields, $"{path}/c[{index}]");
            if (readPart.IsError)
            {
                return Result<BodyElement>.Fail(readPart.Error!);
            }

            var schemaName = part.GetProperty("s").GetString()!;
            var major = part.GetProperty("m").GetInt32();
            components.Add(new BodyPart
            {
                Source = ElementId.Parse(part.GetProperty("i").GetString()!),
                SchemaName = schemaName,
                Major = major,
                Fields = partFields,
                Schema = schemas.Latest(schemaName, major),
            });
            index++;
        }

        var element = new BodyElement
        {
            Source = ElementId.Parse(json.GetProperty("i").GetString()!),
            Name = json.GetProperty("n").GetString()!,
            Fields = fields,
            Components = components,
        };
        index = 0;
        foreach (var child in json.GetProperty("k").EnumerateArray())
        {
            var readChild = ReadJson(child, $"{path}/k[{index}]", schemas);
            if (readChild.IsError)
            {
                return readChild;
            }

            element.Children.Add(readChild.Value);
            index++;
        }

        return element;
    }

    private static Result ReadFields(JsonElement json, Dictionary<int, Value> fields, string path)
    {
        foreach (var property in json.EnumerateObject())
        {
            if (!int.TryParse(property.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                return Result.Fail(new HearthError(ErrorCode.FormatError, $"Field key \"{property.Name}\" is not a positive integer.", path));
            }

            var read = ValueJson.Read(property.Value, null, path);
            if (read.IsError)
            {
                return Result.Fail(read.Error);
            }

            fields[id] = read.Value;
        }

        return Result.Ok();
    }
}

/// <summary>The id an instance's copy of a source takes: the same on every machine, and never an id anything else has.</summary>
public static class Derivation
{
    private static ReadOnlySpan<byte> Domain => "hearth.derived/1"u8;

    public static ElementId Of(ElementId instance, ElementId source)
    {
        Span<byte> input = stackalloc byte[Domain.Length + 32];
        Domain.CopyTo(input);
        instance.WriteBytes(input[Domain.Length..]);
        source.WriteBytes(input[(Domain.Length + 16)..]);
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(input, digest);
        return ElementId.FromBytes(digest[..16]);
    }

    /// <summary>
    /// The source of the part an add places with its element, as the instance marker is: taken from the same
    /// override, and never equal to the element's own source, so their copies never share an id.
    /// </summary>
    public static ElementId Part(ElementId source) => Of(source, source);
}
