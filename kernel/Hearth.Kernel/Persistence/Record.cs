using System.Text;
using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Persistence;

public enum RecordKind
{
    World,
    Avatar,
    Prototype,
    Module,
    Persona,
    Collection,
}

public enum Visibility
{
    Private,
    Unlisted,
    Public,
}

/// <summary>Where content came from. A signed, queryable generalisation of the disclosure component Resonite ships.</summary>
public sealed record Provenance
{
    public enum Level
    {
        None,
        Concepts,
        Modifications,
        Generation,
    }

    public static Provenance HumanMade { get; } = new();

    public string Origin { get; init; } = "human_made";

    public IReadOnlyDictionary<string, string> Usage { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<string> Tools { get; init; } = [];

    public bool LiveInteraction { get; init; }

    public static Provenance AiGenerated(params string[] tools) => new()
    {
        Origin = "ai_generated",
        Usage = new Dictionary<string, string> { ["scene"] = nameof(Level.Generation), ["code"] = nameof(Level.Generation) },
        Tools = tools,
    };
}

/// <summary>One saved version: sequence, hash, author, time, message. The history is append-only.</summary>
public sealed record HistoryEntry(int Sequence, ContentHash Hash, ResidentId Author, DateTimeOffset Time, string Message);

/// <summary>
/// A saved record: identity, owner, kind, the canonical body, the content hash over it, the engine
/// range it accepts, its licence, its provenance and its history. Private by default.
/// </summary>
public sealed record Record
{
    public required ElementId Id { get; init; }

    public required RecordKind Kind { get; init; }

    public required string Name { get; init; }

    public required ResidentId Owner { get; init; }

    public string Description { get; init; } = string.Empty;

    public IReadOnlyList<string> Tags { get; init; } = [];

    public Visibility Visibility { get; init; } = Visibility.Private;

    public string Licence { get; init; } = "All rights reserved";

    public int FormatVersion { get; init; } = WorldJson.FormatVersion;

    /// <summary>The record format versions this record loads under, inclusive.</summary>
    public (int Min, int Max) EngineRange { get; init; } = (WorldJson.FormatVersion, WorldJson.FormatVersion);

    public string Body { get; init; } = "{}";

    public ContentHash ContentHash => ContentHash.Of(Body);

    public Provenance Provenance { get; init; } = Provenance.HumanMade;

    public IReadOnlyList<HistoryEntry> History { get; init; } = [];

    /// <summary>The record this one was forked or saved from, for a root record null.</summary>
    public ElementId Parent { get; init; } = ElementId.Empty;

    public bool ReadOnly { get; init; }

    /// <summary>True when this build's record format is inside the declared engine range.</summary>
    public Result CheckEngine(int buildFormat) =>
        buildFormat >= EngineRange.Min && buildFormat <= EngineRange.Max
            ? Result.Ok()
            : Result.Fail(new HearthError(ErrorCode.EngineRangeRejected, $"\"{Name}\" accepts record format {EngineRange.Min} to {EngineRange.Max}; this build reads {buildFormat}.", "engineRange")
                .WithDetail("min", EngineRange.Min.ToString()).WithDetail("max", EngineRange.Max.ToString()).WithDetail("build", buildFormat.ToString()));

    /// <summary>Wraps a world's canonical form as a record.</summary>
    public static Record FromWorld(World world, string name, ResidentId owner, RecordKind kind = RecordKind.World, Provenance? provenance = null)
    {
        var body = WorldJson.Serialize(world);
        return new Record
        {
            Id = ElementId.New(),
            Kind = kind,
            Name = name,
            Owner = owner,
            Body = body,
            FormatVersion = WorldJson.FormatVersion,
            Provenance = provenance ?? Provenance.HumanMade,
            History = [new HistoryEntry(1, ContentHash.Of(body), owner, DateTimeOffset.UtcNow, "created")],
        };
    }

    /// <summary>Appends a new version. The previous hash is kept so a diff reads like a commit.</summary>
    public Record WithBody(string body, ResidentId author, string message)
    {
        var hash = ContentHash.Of(body);
        var history = History.ToList();
        history.Add(new HistoryEntry(history.Count + 1, hash, author, DateTimeOffset.UtcNow, message));
        return this with { Body = body, History = history };
    }

    /// <summary>Loads the world this record holds, checking the engine range and the content hash first.</summary>
    public Result<World> LoadWorld(SchemaRegistry? schemas = null, WorldPolicy? policy = null)
    {
        var engine = CheckEngine(WorldJson.FormatVersion);
        if (engine.IsError)
        {
            return Result<World>.Fail(engine.Error!);
        }

        var parsed = WorldJson.Parse(Body, schemas, policy);
        if (parsed.IsError)
        {
            return parsed;
        }

        // The record's hash is the digest of its body; the world it loads must print back to that body.
        var actual = WorldJson.DocumentHash(parsed.Value);
        var declared = ContentHash;
        return actual == declared
            ? parsed
            : Result<World>.Fail(new HearthError(ErrorCode.HashMismatch, $"\"{Name}\" declares content hash {declared.ToShortString()} but the world its body loads prints to {actual.ToShortString()}.", "contentHash")
                .WithDetail("declared", declared.ToString()).WithDetail("actual", actual.ToString()));
    }

    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, ValueJson.CanonicalWriterOptions()))
        {
            writer.WriteStartObject();
            writer.WriteString("id", Id.ToString());
            writer.WriteString("kind", Kind.ToString().ToLowerInvariant());
            writer.WriteString("name", Name);
            writer.WriteString("owner", Owner.ToString());
            writer.WriteString("description", Description);
            writer.WriteString("visibility", Visibility.ToString().ToLowerInvariant());
            writer.WriteString("licence", Licence);
            writer.WriteNumber("formatVersion", FormatVersion);
            writer.WriteNumber("engineMin", EngineRange.Min);
            writer.WriteNumber("engineMax", EngineRange.Max);
            writer.WriteString("contentHash", ContentHash.ToString());
            writer.WriteString("parent", Parent.ToString());
            writer.WriteBoolean("readOnly", ReadOnly);
            writer.WritePropertyName("tags");
            writer.WriteStartArray();
            foreach (var tag in Tags)
            {
                writer.WriteStringValue(tag);
            }

            writer.WriteEndArray();
            writer.WritePropertyName("provenance");
            writer.WriteStartObject();
            writer.WriteString("origin", Provenance.Origin);
            writer.WriteBoolean("liveInteraction", Provenance.LiveInteraction);
            writer.WritePropertyName("tools");
            writer.WriteStartArray();
            foreach (var tool in Provenance.Tools)
            {
                writer.WriteStringValue(tool);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WritePropertyName("history");
            writer.WriteStartArray();
            foreach (var entry in History)
            {
                writer.WriteStartObject();
                writer.WriteNumber("sequence", entry.Sequence);
                writer.WriteString("hash", entry.Hash.ToString());
                writer.WriteString("author", entry.Author.ToString());
                writer.WriteString("time", entry.Time.ToString("O"));
                writer.WriteString("message", entry.Message);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WritePropertyName("body");
            writer.WriteRawValue(Body);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<Record> Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Result<Record>.Fail(new HearthError(ErrorCode.FormatError, "A record is a JSON object."));
            }

            if (!root.TryGetProperty("body", out var body))
            {
                return Result<Record>.Fail(new HearthError(ErrorCode.FormatError, "A record needs a \"body\".", "body"));
            }

            var history = new List<HistoryEntry>();
            if (root.TryGetProperty("history", out var historyElement) && historyElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var entry in historyElement.EnumerateArray())
                {
                    history.Add(new HistoryEntry(
                        entry.GetProperty("sequence").GetInt32(),
                        ContentHash.Parse(entry.GetProperty("hash").GetString()!),
                        ResidentId.Parse(entry.GetProperty("author").GetString()!),
                        DateTimeOffset.Parse(entry.GetProperty("time").GetString()!),
                        entry.GetProperty("message").GetString() ?? string.Empty));
                }
            }

            var tags = root.TryGetProperty("tags", out var tagsElement) && tagsElement.ValueKind == JsonValueKind.Array
                ? tagsElement.EnumerateArray().Select(static t => t.GetString()!).ToArray()
                : [];
            var tools = new List<string>();
            var origin = "human_made";
            var live = false;
            if (root.TryGetProperty("provenance", out var provenance) && provenance.ValueKind == JsonValueKind.Object)
            {
                origin = provenance.TryGetProperty("origin", out var o) ? o.GetString()! : origin;
                live = provenance.TryGetProperty("liveInteraction", out var l) && l.GetBoolean();
                if (provenance.TryGetProperty("tools", out var toolsElement) && toolsElement.ValueKind == JsonValueKind.Array)
                {
                    tools.AddRange(toolsElement.EnumerateArray().Select(static t => t.GetString()!));
                }
            }

            var record = new Record
            {
                Id = ElementId.Parse(root.GetProperty("id").GetString()!),
                Kind = Enum.Parse<RecordKind>(root.GetProperty("kind").GetString()!, true),
                Name = root.GetProperty("name").GetString()!,
                Owner = ResidentId.Parse(root.GetProperty("owner").GetString()!),
                Description = root.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                Tags = tags,
                Visibility = root.TryGetProperty("visibility", out var v) ? Enum.Parse<Visibility>(v.GetString()!, true) : Visibility.Private,
                Licence = root.TryGetProperty("licence", out var l2) ? l2.GetString()! : "All rights reserved",
                FormatVersion = root.TryGetProperty("formatVersion", out var f) ? f.GetInt32() : WorldJson.FormatVersion,
                EngineRange = (root.TryGetProperty("engineMin", out var emin) ? emin.GetInt32() : WorldJson.FormatVersion, root.TryGetProperty("engineMax", out var emax) ? emax.GetInt32() : WorldJson.FormatVersion),
                Parent = root.TryGetProperty("parent", out var p) && p.ValueKind == JsonValueKind.String && ElementId.TryParse(p.GetString(), out var parent) && !parent.IsEmpty ? parent : ElementId.Empty,
                ReadOnly = root.TryGetProperty("readOnly", out var ro) && ro.GetBoolean(),
                Body = body.GetRawText(),
                Provenance = new Provenance { Origin = origin, LiveInteraction = live, Tools = tools },
                History = history,
            };

            if (root.TryGetProperty("contentHash", out var declared) && declared.ValueKind == JsonValueKind.String && ContentHash.TryParse(declared.GetString(), out var hash) && !hash.IsEmpty && hash != record.ContentHash)
            {
                return Result<Record>.Fail(new HearthError(ErrorCode.HashMismatch, $"\"{record.Name}\" declares content hash {hash.ToShortString()} but its body hashes to {record.ContentHash.ToShortString()}.", "contentHash")
                    .WithDetail("declared", hash.ToString()).WithDetail("actual", record.ContentHash.ToString()));
            }

            return record;
        }
        catch (JsonException exception)
        {
            return Result<Record>.Fail(new HearthError(ErrorCode.FormatError, $"Invalid JSON: {exception.Message}"));
        }
        catch (FormatException exception)
        {
            return Result<Record>.Fail(new HearthError(ErrorCode.FormatError, exception.Message));
        }
        catch (KeyNotFoundException exception)
        {
            return Result<Record>.Fail(new HearthError(ErrorCode.FormatError, $"A record is missing a field: {exception.Message}"));
        }
    }
}

/// <summary>A record store. The official cloud and an on-disk folder implement the same interface, which is what keeps cloud optional.</summary>
public interface IRecordStore
{
    Result<Record> Put(Record record);

    Result<Record> Get(ElementId id);

    IReadOnlyList<Record> List(RecordKind? kind = null);

    Result Delete(ElementId id);
}

public sealed class InMemoryRecordStore : IRecordStore
{
    private readonly Dictionary<ElementId, Record> _records = [];

    public Result<Record> Put(Record record)
    {
        if (record.ReadOnly && _records.TryGetValue(record.Id, out var existing) && existing.ContentHash != record.ContentHash)
        {
            return Result<Record>.Fail(new HearthError(ErrorCode.PermissionDenied, $"\"{record.Name}\" is read-only.", null, null, new Dictionary<string, string> { ["scope"] = "record.save", ["reason"] = "policy" }));
        }

        _records[record.Id] = record;
        return record;
    }

    public Result<Record> Get(ElementId id) =>
        _records.TryGetValue(id, out var record)
            ? record
            : Result<Record>.Fail(new HearthError(ErrorCode.NotFound, $"No record {id.ToShortString()}.", null, null, new Dictionary<string, string> { ["id"] = id.ToString() }));

    public IReadOnlyList<Record> List(RecordKind? kind = null) => _records.Values.Where(r => kind is null || r.Kind == kind).OrderBy(static r => r.Name, StringComparer.Ordinal).ToArray();

    public Result Delete(ElementId id)
    {
        _records.Remove(id);
        return Result.Ok();
    }
}

/// <summary>One JSON file per record under a folder. Writes are atomic: a temp file, then a move.</summary>
public sealed class DiskRecordStore : IRecordStore
{
    public DiskRecordStore(string root)
    {
        Root = root;
        Directory.CreateDirectory(root);
    }

    public string Root { get; }

    private string PathFor(ElementId id) => Path.Combine(Root, id.ToString() + ".record.json");

    public Result<Record> Put(Record record)
    {
        var path = PathFor(record.Id);
        if (record.ReadOnly && File.Exists(path) && Record.Parse(File.ReadAllText(path)).Value.ContentHash != record.ContentHash)
        {
            return Result<Record>.Fail(new HearthError(ErrorCode.PermissionDenied, $"\"{record.Name}\" is read-only.", null, null, new Dictionary<string, string> { ["scope"] = "record.save", ["reason"] = "policy" }));
        }

        var temp = path + ".tmp";
        File.WriteAllText(temp, record.ToJson());
        File.Move(temp, path, overwrite: true);
        return record;
    }

    public Result<Record> Get(ElementId id)
    {
        var path = PathFor(id);
        return File.Exists(path)
            ? Record.Parse(File.ReadAllText(path))
            : Result<Record>.Fail(new HearthError(ErrorCode.NotFound, $"No record {id.ToShortString()} in {Root}.", null, null, new Dictionary<string, string> { ["id"] = id.ToString() }));
    }

    public IReadOnlyList<Record> List(RecordKind? kind = null) =>
        Directory.GetFiles(Root, "*.record.json").Select(file => Record.Parse(File.ReadAllText(file))).Where(static r => r.IsOk).Select(static r => r.Value).Where(r => kind is null || r.Kind == kind).OrderBy(static r => r.Name, StringComparer.Ordinal).ToArray();

    public Result Delete(ElementId id)
    {
        var path = PathFor(id);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Result.Ok();
    }
}
