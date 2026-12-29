using System.Text.Json;
using System.Text.Json.Nodes;
using Hearth.Kernel;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Values;

namespace Hearth.Host.Threshold;

/// <summary>Everything a tool needs to answer one call.</summary>
public sealed record ToolContext(World World, Resident Caller, JsonObject Arguments, string? IdempotencyKey);

/// <summary>One tool on the Threshold surface.</summary>
public sealed record Tool(string Name, string? Scope, string Description, string InputSchema, Func<ToolContext, Result<JsonObject>> Call)
{
    /// <summary>Reads an argument that must be present.</summary>
    public static Result<T> Arg<T>(ToolContext context, string name)
    {
        if (context.Arguments[name] is not { } node)
        {
            return Result<T>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Argument \"{name}\" is required.", $"arguments/{name}"));
        }

        try
        {
            return node.GetValue<T>();
        }
        catch (FormatException)
        {
            return Result<T>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Argument \"{name}\" has the wrong type.", $"arguments/{name}"));
        }
    }

    public static Result<List<string>> Ids(ToolContext context, string name)
    {
        if (context.Arguments[name] is not JsonArray array)
        {
            return Result<List<string>>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Argument \"{name}\" is a list of ids.", $"arguments/{name}"));
        }

        var ids = new List<string>();
        foreach (var item in array)
        {
            if (item is not { } node || node.GetValue<string>() is not { } text || !ElementId.TryParse(text, out _))
            {
                return Result<List<string>>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Every entry of \"{name}\" is a 32-character id.", $"arguments/{name}"));
            }

            ids.Add(text);
        }

        return ids;
    }
}

/// <summary>
/// The Phase 0 tool surface. Every tool names its scope; the session checks the scope before the
/// tool runs. Text that came from a resident goes on the wire as an untrusted object.
/// </summary>
public static class Tools
{
    public static readonly Tool SceneDescribe = new(
        "scene.describe",
        Scopes.PerceiveScene,
        "Describes the scene: every entity the caller may perceive, by path, with its components.",
        """{"type":"object","properties":{"zone":{"type":"string"}},"additionalProperties":false}""",
        static context =>
        {
            var world = context.World;
            var entities = new JsonArray();
            var names = new JsonArray();
            foreach (var entity in world.Descendants(world.Root))
            {
                var path = world.PathOf(entity.Id);
                var position = entity.Position;
                entities.Add(new JsonObject
                {
                    ["id"] = entity.Id.ToString(),
                    ["name"] = UntrustedName(entity, names),
                    ["path"] = path,
                    ["position"] = position is null ? null : JsonNode.Parse(position.ToJson())?["value"]?.DeepClone(),
                    ["components"] = new JsonArray(world.ComponentsOf(entity).Select(static c => (JsonNode?)JsonValue.Create(c.SchemaName)).ToArray()),
                    ["children"] = new JsonArray(entity.Children.Select(static id => (JsonNode?)JsonValue.Create(id.ToString())).ToArray()),
                });
            }

            return new JsonObject { ["name"] = world.Name ?? string.Empty, ["entities"] = entities, ["untrustedNames"] = names };
        });

    public static readonly Tool EntitiesGet = new(
        "entities.get",
        Scopes.PerceiveScene,
        "Reads entities by id with their fields and components.",
        """{"type":"object","properties":{"ids":{"type":"array","items":{"type":"string"}}},"required":["ids"],"additionalProperties":false}""",
        static context =>
        {
            var ids = Tool.Ids(context, "ids");
            if (ids.IsError)
            {
                return Result<JsonObject>.Fail(ids.Error);
            }

            var world = context.World;
            var entities = new JsonArray();
            var names = new JsonArray();
            foreach (var text in ids.Value)
            {
                var id = ElementId.Parse(text);
                if (!world.TryGetEntity(id, out var entity))
                {
                    return Result<JsonObject>.Fail(new HearthError(ErrorCode.NotFound, $"No entity {id.ToShortString()}.", "arguments/ids"));
                }

                var fields = new JsonObject();
                foreach (var (fieldId, value) in entity.Fields.Values)
                {
                    fields[fieldId.ToString()] = fieldId == EntitySchema.NameField ? UntrustedName(entity, names) : JsonNode.Parse(value.ToJson(world.SchemaOf(entity.Id)?.Field(fieldId)?.Type));
                }

                var components = new JsonArray();
                foreach (var component in world.ComponentsOf(entity))
                {
                    var componentFields = new JsonObject();
                    foreach (var (fieldId, value) in component.Fields.Values)
                    {
                        componentFields[fieldId.ToString()] = JsonNode.Parse(value.ToJson(component.Schema?.Field(fieldId)?.Type));
                    }

                    components.Add(new JsonObject { ["id"] = component.Id.ToString(), ["schema"] = component.SchemaName, ["dormant"] = component.Dormant, ["fields"] = componentFields });
                }

                entities.Add(new JsonObject { ["id"] = id.ToString(), ["fields"] = fields, ["components"] = components });
            }

            return new JsonObject { ["entities"] = entities, ["untrustedNames"] = names };
        });

    public static readonly Tool ResidentsNearby = new(
        "residents.nearby",
        Scopes.PerceiveScene,
        "Lists the residents of the session and how far their bodies are from the caller's.",
        """{"type":"object","properties":{"radius":{"type":"number"}},"additionalProperties":false}""",
        static context =>
        {
            var radius = Tool.Arg<double>(context, "radius");
            var limit = radius.IsOk ? radius.Value : 5;
            var world = context.World;
            var residents = new JsonArray();
            foreach (var r in world.Residents)
            {
                residents.Add(new JsonObject
                {
                    ["id"] = r.Id.ToString(),
                    ["name"] = new JsonObject { ["text"] = r.DisplayName, ["untrusted"] = !r.IsSystem, ["from"] = r.Id.ToString() },
                    ["kind"] = r.Kind.ToString().ToLowerInvariant(),
                    ["distance"] = Distance(world, context.Caller, r),
                });
            }

            return new JsonObject { ["radius"] = limit, ["residents"] = residents };
        });

    public static readonly Tool ChatSend = new(
        "chat.send",
        Scopes.SocialChat,
        "Sends a line of text to the session channel. The line is recorded in the chronicle under the caller's name.",
        """{"type":"object","properties":{"text":{"type":"string","maxLength":2000}},"required":["text"],"additionalProperties":false}""",
        static context =>
        {
            var text = Tool.Arg<string>(context, "text");
            if (text.IsError)
            {
                return Result<JsonObject>.Fail(text.Error);
            }

            if (text.Value.Length > 2000)
            {
                return Result<JsonObject>.Fail(new HearthError(ErrorCode.ValidationFailed, "A chat line is at most 2,000 characters.", "arguments/text"));
            }

            var committed = context.World.Commit(new Notice($"chat: {text.Value}") { Note = text.Value }, context.Caller.Id, LayerId.Session);
            if (committed.IsError)
            {
                return Result<JsonObject>.Fail(committed.Error);
            }

            return new JsonObject { ["sequence"] = committed.Value.LastSequence, ["channel"] = "session" };
        });

    public static readonly Tool EntitySet = new(
        "entity.set",
        Scopes.CreateDraft,
        "Sets one field of an entity in the caller's own draft. Nothing becomes shared until a maker promotes the draft.",
        """{"type":"object","properties":{"entity":{"type":"string"},"field":{"type":"string"},"value":{}},"required":["entity","field","value"],"additionalProperties":false}""",
        static context =>
        {
            var entityText = Tool.Arg<string>(context, "entity");
            var field = Tool.Arg<string>(context, "field");
            if (entityText.IsError)
            {
                return Result<JsonObject>.Fail(entityText.Error);
            }

            if (field.IsError)
            {
                return Result<JsonObject>.Fail(field.Error);
            }

            if (!ElementId.TryParse(entityText.Value, out var entityId))
            {
                return Result<JsonObject>.Fail(new HearthError(ErrorCode.ValidationFailed, "Argument \"entity\" is a 32-character id.", "arguments/entity"));
            }

            var world = context.World;
            var schema = world.SchemaOf(entityId) ?? world.Schemas.Latest(EntitySchema.Name, 1)!;
            var fieldDef = schema.Field(field.Value);
            if (fieldDef is null)
            {
                return Result<JsonObject>.Fail(new HearthError(ErrorCode.ValidationFailed, $"{field.Value} is not a field of {schema.Name}.", "arguments/field"));
            }

            var value = ValueJson.Read(JsonSerializer.SerializeToElement(context.Arguments["value"]!), fieldDef.Type, "arguments/value");
            if (value.IsError)
            {
                return Result<JsonObject>.Fail(value.Error!);
            }

            var draft = world.OpenDraft(context.Caller.Id);
            var committed = world.Commit(new SetField(entityId, fieldDef.Id, value.Value), context.Caller.Id, draft.Id);
            if (committed.IsError)
            {
                return Result<JsonObject>.Fail(committed.Error);
            }

            return new JsonObject { ["sequence"] = committed.Value.LastSequence, ["draft"] = draft.Id.Value.ToString() };
        });

    public static readonly Tool SessionInfo = new(
        "session.info",
        null,
        "The tick, the residents and the content hash of the shared world.",
        """{"type":"object","properties":{},"additionalProperties":false}""",
        static context => new JsonObject
        {
            ["tick"] = context.World.Tick,
            ["residents"] = new JsonArray(context.World.Residents.Select(static r => (JsonNode?)new JsonObject { ["id"] = r.Id.ToString(), ["name"] = r.DisplayName, ["kind"] = r.Kind.ToString().ToLowerInvariant() }).ToArray()),
            ["chronicle"] = context.World.Chronicle.LastSequence,
            ["hash"] = WorldJson.Hash(context.World).ToString(),
        });

    public static readonly Tool SelfScopes = new(
        "self.scopes",
        null,
        "The scopes the caller holds, those withheld from everyone, and any tier denial.",
        """{"type":"object","properties":{},"additionalProperties":false}""",
        static context => new JsonObject
        {
            ["scopes"] = new JsonArray(context.World.Policy.EffectiveScopes(context.Caller).Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
            ["withheld"] = new JsonArray(context.World.Policy.WithheldScopes.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
        });

    public static readonly Tool[] All =
    [
        SceneDescribe, EntitiesGet, ResidentsNearby, ChatSend, EntitySet, SessionInfo, SelfScopes,
    ];

    /// <summary>The prefix that marks a chronicle notice as a chat line.</summary>
    public const string ChatPrefix = "chat: ";

    public static bool IsChat(string? note) => note is not null && note.StartsWith(ChatPrefix, StringComparison.Ordinal);

    public static string ChatText(string note) => note[ChatPrefix.Length..];

    private static JsonObject UntrustedName(Entity entity, JsonArray names)
    {
        var name = entity.Name;
        var wrapped = new JsonObject { ["text"] = name, ["untrusted"] = true, ["from"] = entity.Id.ToString() };
        if (name.Length > 0)
        {
            names.Add(wrapped.DeepClone());
        }

        return wrapped;
    }

    private static double? Distance(World world, Resident from, Resident to)
    {
        // Bodies do not exist yet in Phase 0; the distance is null until avatars attach.
        return null;
    }
}
