using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Hearth.Kernel;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Host.Threshold;

/// <summary>What one authenticated agent is allowed to do, and what it has spent.</summary>
public sealed class AgentTicket
{
    public required Resident Resident { get; init; }

    public required string Token { get; init; }

    public int ToolCallsThisMinute { get; set; }

    public DateTime MinuteStarted { get; set; } = DateTime.UtcNow;

    public int ToolCallsPerMinute { get; init; } = 60;
}

/// <summary>
/// The Threshold protocol as a pure function: one line of JSON in, zero or more lines out. Nothing
/// here touches a socket, so the whole protocol is tested without a network. The server owns the
/// connection and the event feed; the session owns meaning.
/// </summary>
public sealed class ThresholdSession
{
    public const string Protocol = "0";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    private readonly World _world;

    private readonly Dictionary<string, AgentTicket> _tickets;

    private readonly HashSet<string> _subscribed = [];

    private ulong _lastDelivered;

    public ThresholdSession(World world, IEnumerable<AgentTicket> tickets)
    {
        _world = world;
        _tickets = tickets.ToDictionary(static t => t.Token, StringComparer.Ordinal);
    }

    public Resident? Resident { get; private set; }

    public AgentTicket? Ticket { get; private set; }

    public bool HelloDone { get; private set; }

    /// <summary>Event names this session will receive, in the order they were subscribed.</summary>
    public IReadOnlyCollection<string> Subscribed => _subscribed;

    /// <summary>Handles one request line. Returns the response line, followed by any events to push.</summary>
    public IReadOnlyList<string> Handle(string line)
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(line);
        }
        catch (JsonException exception)
        {
            return [Error(null, -32700, $"Parse error: {exception.Message}", null)];
        }

        if (node is not JsonObject request || request["jsonrpc"]?.GetValue<string>() != "2.0")
        {
            return [Error(null, -32600, "Invalid Request: expected a JSON-RPC 2.0 object.", null)];
        }

        var id = request["id"]?.DeepClone();
        var method = request["method"]?.GetValue<string>();
        if (method is null)
        {
            return [Error(id, -32600, "Invalid Request: a request needs a method.", null)];
        }

        var wantsReply = id is not null;
        var replies = new List<string>();
        switch (method)
        {
            case "hello":
                HelloDone = true;
                replies.Add(Result(id, new JsonObject
                {
                    ["protocol"] = Protocol,
                    ["host"] = $"hearth {Program.Version}",
                    ["manifest"] = Manifest(),
                    ["capabilities"] = new JsonArray("events", "tools"),
                }));
                break;

            case "authenticate":
            {
                var token = request["params"]?["token"]?.GetValue<string>();
                if (token is null || !_tickets.TryGetValue(token, out var ticket) || ticket.Resident.IsSystem)
                {
                    replies.Add(Fail(id, new HearthError(ErrorCode.AuthenticationFailed, "That token does not name an agent of this host.", "token")));
                    break;
                }

                Ticket = ticket;
                Resident = ticket.Resident;
                if (!_world.Residents.Any(r => r.Id == ticket.Resident.Id))
                {
                    var joined = _world.Join(ticket.Resident);
                    if (joined.IsError)
                    {
                        replies.Add(Fail(id, joined.Error!));
                        break;
                    }
                }

                replies.Add(Result(id, new JsonObject
                {
                    ["residentId"] = ticket.Resident.Id.ToString(),
                    ["name"] = ticket.Resident.DisplayName,
                    ["kind"] = ticket.Resident.Kind.ToString().ToLowerInvariant(),
                    ["tier"] = ticket.Resident.Tier.ToString().ToLowerInvariant(),
                    ["role"] = ticket.Resident.Role.ToString().ToLowerInvariant(),
                    ["scopes"] = ScopesArray(ticket.Resident),
                }));
                break;
            }

            case "subscribe" or "unsubscribe":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                var add = method == "subscribe";
                foreach (var name in request["params"]?["events"]?.AsArray() ?? [])
                {
                    var text = name?.GetValue<string>();
                    if (text is null)
                    {
                        continue;
                    }

                    if (add)
                    {
                        _subscribed.Add(text);
                    }
                    else
                    {
                        _subscribed.Remove(text);
                    }
                }

                replies.Add(Result(id, new JsonObject { ["subscribed"] = new JsonArray(_subscribed.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()) }));
                break;
            }

            case "tools/list":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                var tools = new JsonArray();
                foreach (var tool in Tools.All)
                {
                    var allowed = tool.Scope is null || _world.Can(agent.Id, tool.Scope).Allowed;
                    tools.Add(new JsonObject
                    {
                        ["name"] = tool.Name,
                        ["scope"] = tool.Scope,
                        ["allowed"] = allowed,
                        ["description"] = tool.Description,
                        ["inputSchema"] = JsonNode.Parse(tool.InputSchema),
                    });
                }

                replies.Add(Result(id, new JsonObject { ["tools"] = tools }));
                break;
            }

            case "tools/call":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                var name = request["params"]?["name"]?.GetValue<string>();
                var tool = Tools.All.FirstOrDefault(t => t.Name == name);
                if (tool is null)
                {
                    replies.Add(Fail(id, new HearthError(ErrorCode.NotFound, $"There is no tool \"{name}\".", "name")));
                    break;
                }

                if (RateLimit(replies, id, agent))
                {
                    break;
                }

                var decision = tool.Scope is null ? Decision.Allow : _world.Can(agent.Id, tool.Scope);
                if (!decision.Allowed)
                {
                    replies.Add(Fail(id, decision.ToError($"Tool {tool.Name}")));
                    break;
                }

                var arguments = request["params"]?["arguments"] as JsonObject ?? [];
                var outcome = tool.Call(new ToolContext(_world, agent, arguments, request["params"]?["idempotencyKey"]?.GetValue<string>()));
                if (outcome.IsError)
                {
                    replies.Add(Fail(id, outcome.Error!));
                    break;
                }

                replies.Add(Result(id, outcome.Value));
                break;
            }

            case "events.since":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                var since = request["params"]?["sequence"]?.GetValue<ulong>() ?? 0;
                var limit = request["params"]?["limit"]?.GetValue<int>() ?? 100;
                // "since" is a boundary, not an event: 0 means from the beginning. It is Gone only when
                // events the agent has not seen were dropped from the chronicle before this point.
                var first = _world.Chronicle.FirstSequence;
                if (since > 0 && since + 1 < first)
                {
                    replies.Add(Fail(id, new HearthError(ErrorCode.Gone, $"Events after sequence {since} are no longer retained (the chronicle holds {first} to {_world.Chronicle.LastSequence}).", "sequence")
                        .WithDetail("first", first.ToString()).WithDetail("last", _world.Chronicle.LastSequence.ToString())));
                    break;
                }

                var events = new JsonArray();
                ulong next = since;
                foreach (var e in _world.Chronicle.Since(since).Take(Math.Clamp(limit, 1, 1000)))
                {
                    if (Delivers(e))
                    {
                        events.Add(EventJson(e));
                    }

                    next = e.Sequence;
                }

                replies.Add(Result(id, new JsonObject { ["events"] = events, ["next"] = next, ["remaining"] = (long)_world.Chronicle.LastSequence - (long)next }));
                break;
            }

            case "session.info":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                replies.Add(Result(id, new JsonObject
                {
                    ["tick"] = _world.Tick,
                    ["residents"] = new JsonArray(_world.Residents.Select(r => (JsonNode?)new JsonObject { ["id"] = r.Id.ToString(), ["name"] = r.DisplayName, ["kind"] = r.Kind.ToString().ToLowerInvariant() }).ToArray()),
                    ["chronicle"] = _world.Chronicle.LastSequence,
                    ["hash"] = WorldJson.Hash(_world).ToString(),
                }));
                break;
            }

            case "self.scopes":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                replies.Add(Result(id, ScopesObject(agent)));
                break;
            }

            case "self.budget":
            {
                if (NeedAgent(id, replies, out var agent))
                {
                    return replies;
                }

                replies.Add(Result(id, Budget()));
                break;
            }

            default:
                replies.Add(Error(id, -32601, $"Method not found: {method}", null));
                break;
        }

        return replies;
    }

    /// <summary>The events since the last push that this session subscribed to.</summary>
    public IReadOnlyList<string> Drain()
    {
        if (Resident is null)
        {
            return [];
        }

        var lines = new List<string>();
        foreach (var e in _world.Chronicle.Since(_lastDelivered))
        {
            _lastDelivered = e.Sequence;
            if (Delivers(e))
            {
                lines.Add(EventJson(e).ToJsonString(Json));
            }
        }

        return lines;
    }

    private bool NeedAgent(JsonNode? id, List<string> replies, out Resident agent)
    {
        agent = Resident!;
        if (Resident is null)
        {
            replies.Add(Fail(id, new HearthError(ErrorCode.AuthenticationFailed, "Authenticate first.", null)));
            return true;
        }

        return false;
    }

    private bool RateLimit(List<string> replies, JsonNode? id, Resident agent)
    {
        var ticket = Ticket!;
        var now = DateTime.UtcNow;
        if (now - ticket.MinuteStarted >= TimeSpan.FromMinutes(1))
        {
            ticket.MinuteStarted = now;
            ticket.ToolCallsThisMinute = 0;
        }

        ticket.ToolCallsThisMinute++;
        if (ticket.ToolCallsThisMinute > ticket.ToolCallsPerMinute)
        {
            replies.Add(Fail(id, new HearthError(ErrorCode.RateLimited, $"Tool calls are limited to {ticket.ToolCallsPerMinute} a minute.", null)
                .WithDetail("retryAfterMs", ((int)(TimeSpan.FromMinutes(1) - (now - ticket.MinuteStarted)).TotalMilliseconds).ToString())));
            return true;
        }

        return false;
    }

    /// <summary>
    /// The Threshold event name for a chronicle event. Chat is its own event, gated by social.read;
    /// every other notice is an alert, always delivered; a mutation is a delta.
    /// </summary>
    public static string EventName(ChronicleEvent e) => e.Kind == OpKind.Notice
        ? (Tools.IsChat(e.Note) ? "chat.message" : "session.alert")
        : "world.delta";

    private bool Delivers(ChronicleEvent e)
    {
        var name = EventName(e);
        if (!(_subscribed.Contains("*") || _subscribed.Contains(name)))
        {
            return false;
        }

        var gate = name switch
        {
            "chat.message" => Scopes.SocialRead,
            "world.delta" => Scopes.PerceiveScene,
            _ => null,
        };
        return gate is null || Resident is not null && _world.Can(Resident.Id, gate).Allowed;
    }

    private JsonObject Manifest() => new()
    {
        ["name"] = _world.Name ?? string.Empty,
        ["entities"] = _world.EntityCount,
        ["components"] = _world.ComponentCount,
        ["chronicle"] = _world.Chronicle.LastSequence,
        ["agentTiersAdmitted"] = new JsonArray(_world.Policy.AgentTiersAdmitted.Select(static t => (JsonNode?)JsonValue.Create(t.ToString().ToLowerInvariant())).ToArray()),
        ["maxAgents"] = _world.Policy.MaxAgents == int.MaxValue ? -1 : _world.Policy.MaxAgents,
        ["zones"] = new JsonArray(),
    };

    private JsonArray ScopesArray(Resident agent) => new(_world.Policy.EffectiveScopes(agent).Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray());

    private JsonObject ScopesObject(Resident agent) => new()
    {
        ["scopes"] = ScopesArray(agent),
        ["withheld"] = new JsonArray(_world.Policy.WithheldScopes.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
        ["denied"] = new JsonObject { ["reason"] = agent.IsAgent && !_world.Policy.AgentTiersAdmitted.Contains(agent.Tier) ? "tier" : null, ["scopes"] = new JsonArray() },
    };

    private JsonObject Budget() => new()
    {
        ["toolCallsThisMinute"] = Ticket?.ToolCallsThisMinute ?? 0,
        ["toolCallsPerMinute"] = Ticket?.ToolCallsPerMinute ?? 0,
        ["fuelRemaining"] = 10_000,
        ["fuelPerTick"] = 10_000,
        ["resetAt"] = (Ticket is null ? DateTime.UtcNow : Ticket.MinuteStarted.AddMinutes(1)).ToString("O"),
    };

    private string Result(JsonNode? id, JsonObject result)
    {
        var o = new JsonObject { ["jsonrpc"] = "2.0", ["result"] = result, ["budget"] = Budget() };
        if (id is not null)
        {
            o["id"] = id;
        }

        return o.ToJsonString(Json);
    }

    private string Fail(JsonNode? id, HearthError error) => Error(id, -32000, error.Message, ErrorData(error));

    private static JsonObject ErrorData(HearthError error) => new()
    {
        ["code"] = error.Code.ToString(),
        ["message"] = error.Message,
        ["path"] = error.Path,
        ["details"] = error.Details.Count == 0 ? null : new JsonObject(error.Details.Select(static kv => new KeyValuePair<string, JsonNode?>(kv.Key, kv.Value)).ToArray()),
    };

    private static string Error(JsonNode? id, int code, string message, JsonObject? data)
    {
        var o = new JsonObject { ["jsonrpc"] = "2.0", ["error"] = new JsonObject { ["code"] = code, ["message"] = message, ["data"] = data } };
        if (id is not null)
        {
            o["id"] = id;
        }

        return o.ToJsonString(Json);
    }

    private static JsonObject EventJson(ChronicleEvent e) => new()
    {
        ["jsonrpc"] = "2.0",
        ["method"] = "events",
        ["params"] = new JsonObject
        {
            ["sequence"] = e.Sequence,
            ["name"] = EventName(e),
            ["data"] = new JsonObject
            {
                ["kind"] = e.Kind.ToString(),
                ["target"] = e.Target.ToString(),
                ["field"] = e.FieldId,
                ["before"] = e.Before is null ? null : JsonNode.Parse(e.Before.ToJson()),
                ["after"] = e.After is null ? null : JsonNode.Parse(e.After.ToJson()),
                ["actor"] = e.Actor.ToString(),
                ["tick"] = e.Tick,
                ["note"] = e.Note is null ? null : Untrusted(e.Note, e.Actor),
                ["text"] = Tools.IsChat(e.Note) ? Untrusted(Tools.ChatText(e.Note!), e.Actor) : null,
                ["channel"] = Tools.IsChat(e.Note) ? "session" : null,
                ["from"] = Tools.IsChat(e.Note) ? e.Actor.ToString() : null,
            },
        },
    };

    /// <summary>Text that came from a resident is never a bare string on the wire.</summary>
    public static JsonObject Untrusted(string text, ResidentId from) => new()
    {
        ["text"] = text,
        ["untrusted"] = true,
        ["from"] = from.ToString(),
    };
}
