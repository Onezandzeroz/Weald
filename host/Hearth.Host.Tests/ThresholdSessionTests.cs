using Xunit;
using System.Text.Json.Nodes;
using Hearth.Host.Threshold;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;

namespace Hearth.Host.Tests;

/// <summary>
/// The Threshold protocol without a socket: every rule the smoke test's agent, who holds every
/// scope, cannot reach. The session is a function of lines, so these run in milliseconds.
/// </summary>
public class ThresholdSessionTests
{
    private static readonly string Token = "ab" + new string('0', 62);

    private static readonly string OtherToken = "cd" + new string('0', 62);

    private static (ThresholdSession Session, JsonObject Result) Call(ThresholdSession session, string method, JsonObject? args = null, string tool = "tools/call")
    {
        var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method };
        if (args is not null)
        {
            request["params"] = args;
        }

        var reply = JsonNode.Parse(Assert.Single(session.Handle(request.ToJsonString())))!;
        return (session, reply["result"]!.AsObject());
    }

    private static JsonObject Error(ThresholdSession session, string method, JsonObject? args = null)
    {
        var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method };
        if (args is not null)
        {
            request["params"] = args;
        }

        return JsonNode.Parse(Assert.Single(session.Handle(request.ToJsonString())))!["error"]!.AsObject();
    }

    private static ThresholdSession NewSession(World? world = null, TrustTier tier = TrustTier.Provisional)
    {
        world ??= WorldJson.Parse(File.ReadAllText(Path.Combine(FindRoot(), "corpus", "worlds", "first-light", "world.body.json"))).Value;
        var agent = Resident.Agent("scout", tier);
        return new ThresholdSession(world, [new AgentTicket { Resident = agent, Token = Token }, new AgentTicket { Resident = Resident.Agent("other"), Token = OtherToken }]);
    }

    [Fact]
    public void Hello_works_before_authentication_and_everything_else_does_not()
    {
        var session = NewSession();
        var hello = Call(session, "hello").Result;
        Assert.Equal("0", hello["protocol"]!.GetValue<string>());
        Assert.Equal("First Light", hello["manifest"]!["name"]!.GetValue<string>());

        foreach (var method in new[] { "tools/list", "subscribe", "session.info", "self.scopes", "events.since", "tools/call" })
        {
            var error = Error(session, method);
            Assert.Equal("AuthenticationFailed", error["data"]!["code"]!.GetValue<string>());
        }
    }

    [Fact]
    public void A_bad_token_is_refused_and_a_good_one_admits()
    {
        var session = NewSession();
        var bad = Error(session, "authenticate", new JsonObject { ["token"] = new string('f', 64) });
        Assert.Equal("AuthenticationFailed", bad["data"]!["code"]!.GetValue<string>());
        Assert.Null(session.Resident);

        var me = Call(session, "authenticate", new JsonObject { ["token"] = Token }).Result;
        Assert.Equal("scout", me["name"]!.GetValue<string>());
        Assert.Equal("agent", me["kind"]!.GetValue<string>());
        Assert.Contains("perceive.scene", me["scopes"]!.AsArray().Select(static s => s!.GetValue<string>()));
    }

    [Fact]
    public void A_scope_refusal_names_the_scope_and_the_reason()
    {
        // A world whose policy withholds chat from everyone.
        var world = WorldJson.Parse(File.ReadAllText(Path.Combine(FindRoot(), "corpus", "worlds", "first-light", "world.body.json"))).Value;
        var session = NewSession(world);
        Call(session, "authenticate", new JsonObject { ["token"] = Token });

        // Withhold social.chat by moving the agent to a tier the policy refuses... simplest: a read-only policy.
        var readOnly = new WorldPolicy { WithheldScopes = new HashSet<string> { Scopes.SocialChat } };
        var closed = WorldJson.Parse(WorldJson.Serialize(world), policy: readOnly).Value;
        var refusedSession = new ThresholdSession(closed, [new AgentTicket { Resident = Resident.Agent("scout"), Token = Token }]);
        Call(refusedSession, "authenticate", new JsonObject { ["token"] = Token });

        var error = Error(refusedSession, "tools/call", new JsonObject { ["name"] = "chat.send", ["arguments"] = new JsonObject { ["text"] = "hi" } });
        Assert.Equal("PermissionDenied", error["data"]!["code"]!.GetValue<string>());
        Assert.Equal("social.chat", error["data"]!["details"]!["scope"]!.GetValue<string>());
        Assert.Equal("policy", error["data"]!["details"]!["reason"]!.GetValue<string>());

        // And the tool is listed as not allowed, so the refusal is legible before it happens.
        var tools = Call(refusedSession, "tools/list").Result["tools"]!.AsArray();
        var chat = tools.Single(static t => t!["name"]!.GetValue<string>() == "chat.send")!;
        Assert.False(chat["allowed"]!.GetValue<bool>());
        Assert.True(tools.Single(static t => t!["name"]!.GetValue<string>() == "scene.describe")!["allowed"]!.GetValue<bool>());
    }

    [Fact]
    public void An_agent_whose_tier_is_not_admitted_cannot_even_authenticate()
    {
        var world = WorldJson.Parse(File.ReadAllText(Path.Combine(FindRoot(), "corpus", "worlds", "first-light", "world.body.json")), policy: new WorldPolicy { AgentTiersAdmitted = new HashSet<TrustTier> { TrustTier.Attested } }).Value;
        var session = new ThresholdSession(world, [new AgentTicket { Resident = Resident.Agent("scout", TrustTier.Provisional), Token = Token }]);

        var error = Error(session, "authenticate", new JsonObject { ["token"] = Token });

        Assert.Equal("PermissionDenied", error["data"]!["code"]!.GetValue<string>());
        // The tier gate is the world's policy refusing admission, so the reason is policy.
        Assert.Equal("policy", error["data"]!["details"]!["reason"]!.GetValue<string>());
    }

    [Fact]
    public void Resident_text_is_never_a_bare_string_on_the_wire()
    {
        var session = NewSession();
        Call(session, "authenticate", new JsonObject { ["token"] = Token });
        var scene = Call(session, "tools/call", new JsonObject { ["name"] = "scene.describe", ["arguments"] = new JsonObject() }).Result;

        foreach (var entity in scene["entities"]!.AsArray())
        {
            var name = entity!["name"]!;
            Assert.True(name["untrusted"]!.GetValue<bool>());
            Assert.IsType<JsonObject>(name);
        }

        Assert.Equal("Lamp", scene["entities"]!.AsArray().Select(static e => e!["name"]!["text"]!.GetValue<string>()).Single(static n => n == "Lamp"));
    }

    [Fact]
    public void A_tool_call_past_the_rate_limit_is_Refused_with_a_retry_time()
    {
        var session = NewSession();
        Call(session, "authenticate", new JsonObject { ["token"] = Token });
        JsonObject? last = null;
        for (var i = 0; i < 61; i++)
        {
            var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = i, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = "session.info", ["arguments"] = new JsonObject() } };
            last = JsonNode.Parse(Assert.Single(session.Handle(request.ToJsonString())))!.AsObject();
        }

        var error = last!["error"]!.AsObject();
        Assert.Equal("RateLimited", error["data"]!["code"]!.GetValue<string>());
        Assert.True(int.Parse(error["data"]!["details"]!["retryAfterMs"]!.GetValue<string>()) is > 0 and <= 60_000);
    }

    [Fact]
    public void Events_since_zero_is_everything_and_past_the_end_is_empty()
    {
        var session = NewSession();
        Call(session, "authenticate", new JsonObject { ["token"] = Token });
        Call(session, "subscribe", new JsonObject { ["events"] = new JsonArray("world.delta", "chat.message") });
        Call(session, "tools/call", new JsonObject { ["name"] = "chat.send", ["arguments"] = new JsonObject { ["text"] = "one" } });

        var all = Call(session, "events.since", new JsonObject { ["sequence"] = 0 }).Result;
        Assert.Single(all["events"]!.AsArray());
        Assert.Equal("chat.message", all["events"]![0]!["params"]!["name"]!.GetValue<string>());
        Assert.Equal("one", all["events"]![0]!["params"]!["data"]!["text"]!["text"]!.GetValue<string>());
        Assert.True(all["events"]![0]!["params"]!["data"]!["text"]!["untrusted"]!.GetValue<bool>());

        var future = Call(session, "events.since", new JsonObject { ["sequence"] = 9999 }).Result;
        Assert.Empty(future["events"]!.AsArray());
    }

    [Fact]
    public void Malformed_lines_are_JSON_RPC_errors_never_exceptions()
    {
        var session = NewSession();
        Assert.Equal(-32700, JsonNode.Parse(session.Handle("not json")[0])!["error"]!["code"]!.GetValue<int>());
        Assert.Equal(-32600, JsonNode.Parse(session.Handle("[]")[0])!["error"]!["code"]!.GetValue<int>());
        Assert.Equal(-32600, JsonNode.Parse(session.Handle("""{"id":1}""")[0])!["error"]!["code"]!.GetValue<int>());
        Assert.Equal(-32601, JsonNode.Parse(session.Handle("""{"jsonrpc":"2.0","id":1,"method":"nope"}""")[0])!["error"]!["code"]!.GetValue<int>());
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Hearth.slnx not found");
    }
}
