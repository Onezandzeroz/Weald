using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Hearth.Kernel;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Reactive;
using Hearth.Host.Threshold;
using Hearth.Kernel.Schemas;
using Hearth.Presentation;

namespace Hearth.Host;

/// <summary>
/// The Hearth command line. Everything here runs headless: no window, no renderer, no engine.
/// </summary>
public static class Program
{
    public const string Version = "0.1.0";

    public static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "help" or "--help" or "-h")
        {
            Usage();
            return args.Length == 0 ? 2 : 0;
        }

        try
        {
            return args[0] switch
            {
                "version" => Print($"hearth {Version} (.NET {Environment.Version}, record format {WorldJson.FormatVersion}, presentation contract v{RenderPacket.CurrentVersion})"),
                "hash" => HashCommand(args),
                "schema" => SchemaCommand(args),
                "kindling" => KindlingCommand(args),
                "host" => HostCommand(args),
                "lint" => LintCommand(args),
                _ => Fail($"Unknown command \"{args[0]}\"."),
            };
        }
        catch (HearthException exception)
        {
            return Fail(exception.Error.ToString());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Fail(exception.Message);
        }
    }

    private static void Usage()
    {
        Console.WriteLine(
            """
            hearth: the headless host

            hearth version
            hearth hash <file>                      Content hash of a record or world body
            hearth schema fingerprint <file>        Fingerprint of a schema document
            hearth kindling check <file>            Compile an Ember; print the typed error or what it compiled into
            hearth kindling print <file>            Parse a Kindling file and print it canonically
            hearth kindling test <file>            Run the Ember's tests headlessly
            hearth kindling schema-pack             The catalogue of types, built-ins and schemas that Forge reads
            hearth host run <world> [--ticks N] [--fire Component.event(fixture)] [--realtime] [--listen host:port] [--agent NAME] [--chronicle] [--pull]
            hearth lint <world> [--hz 90] [--pixels WIDTHxHEIGHT] [--passes N] [--meshes file.json]
                                                Price the scene's frame against the budget rule: a quarter of the frame to spare

            """);
    }

    /// <summary>
    /// Prices a world's render packet with the frame budget rule and prints the ledger. Exit 0 within
    /// the ceiling, 1 over it, 2 when a mesh's cost is not known. The model is the first renderer
    /// spike's, measured on one laptop; the numbers say what that machine would spend.
    /// </summary>
    private static int LintCommand(string[] args)
    {
        if (args.Length < 2)
        {
            return Fail("usage: hearth lint <world> [--hz 90] [--pixels WIDTHxHEIGHT] [--passes N] [--meshes file.json]");
        }

        var hertz = 90.0;
        var pixels = 4032L * 2240L;
        var passes = 2;
        string? catalogue = null;
        var world = string.Empty;
        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--hz" when i + 1 < args.Length && double.TryParse(args[++i], CultureInfo.InvariantCulture, out var hz) && hz > 0:
                    hertz = hz;
                    break;
                case "--pixels" when i + 1 < args.Length && args[++i].Split('x') is [var width, var height] && long.TryParse(width, out var w) && long.TryParse(height, out var h) && w > 0 && h > 0:
                    pixels = w * h;
                    break;
                case "--passes" when i + 1 < args.Length && int.TryParse(args[++i], out var count) && count >= 1:
                    passes = count;
                    break;
                case "--meshes" when i + 1 < args.Length:
                    catalogue = args[++i];
                    break;
                case var path when world.Length == 0 && !path.StartsWith("--", StringComparison.Ordinal):
                    world = path;
                    break;
                default:
                    return Fail($"Unknown or incomplete option \"{args[i]}\".");
            }
        }

        var loaded = WorldFolder.Load(world);
        if (loaded.IsError)
        {
            return Fail(loaded.Error!.ToString());
        }

        // A world folder records its meshes' costs beside its body; --meshes names another.
        if (catalogue is null && Directory.Exists(world) && File.Exists(Path.Combine(world, "meshes.json")))
        {
            catalogue = Path.Combine(world, "meshes.json");
        }

        var meshes = new Dictionary<UInt128, MeshFact>();
        if (catalogue is not null)
        {
            var read = FrameBudget.ReadCatalogue(File.ReadAllText(catalogue));
            if (read.IsError)
            {
                return Fail(read.Error.ToString());
            }

            meshes = read.Value.ToDictionary(static pair => pair.Key, static pair => pair.Value);
        }

        var packet = PacketBuilder.Build(loaded.Value.World, 1, fullReload: true);
        var cost = FrameBudget.Price(packet, meshes, pixels, passes, hertz);
        Console.WriteLine($"scene          {packet.Draws.Count} draws, {packet.Lights.Count} lights, {packet.Poses.Count} poses");
        Console.WriteLine($"frame          {cost.FrameMs:F2} ms at {hertz} Hz; the scene may spend {cost.CeilingMs:F2} ms, a quarter to spare");
        Console.WriteLine($"room           {cost.FixedMs:F2} ms   fixed, at {pixels:N0} pixels");
        Console.WriteLine($"triangles      {cost.TriangleMs:F2} ms   {cost.TrianglePasses:N0} triangle-passes at {FrameCostModel.Spike.TrianglePassNs} ns");
        Console.WriteLine($"draws          {cost.DrawMs:F2} ms   {packet.Draws.Count} at {FrameCostModel.Spike.DrawUs} us");
        Console.WriteLine($"poses          {cost.PoseMs:F2} ms   {packet.Poses.Count} at {FrameCostModel.Spike.PoseUs} us");
        Console.WriteLine($"total          {cost.TotalMs:F2} ms   {cost.Share:P0} of the ceiling");
        if (cost.Unpriced.Count > 0)
        {
            Console.WriteLine($"unpriced       {cost.Unpriced.Count} mesh(es) have no cost in the catalogue: {string.Join(", ", cost.Unpriced.Distinct().Select(static m => m.ToString("x")[..16]))}");
        }

        Console.WriteLine($"verdict        {cost.Verdict switch
        {
            FrameVerdict.Within => "within the budget",
            FrameVerdict.AtTheCeiling => "at the ceiling",
            FrameVerdict.Over => "over the budget",
            _ => "priced only in part: give a mesh catalogue with --meshes",
        }}");
        return cost.Verdict switch
        {
            FrameVerdict.Over => 1,
            FrameVerdict.Unpriced => 2,
            _ => 0,
        };
    }

    private static int KindlingCommand(string[] args)
    {
        if (args.Length == 2 && args[1] == "schema-pack")
        {
            Console.WriteLine(KindlingCommands.SchemaPack());
            return 0;
        }

        if (args.Length != 3 || args[1] is not ("check" or "print" or "test"))
        {
            return Fail("usage: hearth kindling check|print|test <file>, or hearth kindling schema-pack");
        }

        var (code, text) = args[1] switch
        {
            "check" => KindlingCommands.Check(args[2]),
            "print" => KindlingCommands.Print(args[2]),
            _ => KindlingCommands.Test(args[2]),
        };
        Console.WriteLine(text);
        return code;
    }

    private static int HashCommand(string[] args)
    {
        if (args.Length < 2)
        {
            return Fail("usage: hearth hash <file>");
        }

        var text = File.ReadAllText(args[1]);
        var record = Record.Parse(text);
        var hash = record.IsOk ? record.Value.ContentHash : WorldJson.DocumentHash(WorldJson.Parse(text).Value);
        Console.WriteLine(hash.ToString());
        return 0;
    }

    private static int SchemaCommand(string[] args)
    {
        if (args.Length < 3 || args[1] != "fingerprint")
        {
            return Fail("usage: hearth schema fingerprint <file>");
        }

        using var document = JsonDocument.Parse(File.ReadAllText(args[2]));
        var schema = SchemaJson.Read(document.RootElement);
        if (schema.IsError)
        {
            return Fail(schema.Error!.ToString());
        }

        Console.WriteLine(schema.Value.Fingerprint.ToString());
        return 0;
    }

    private static int HostCommand(string[] args)
    {
        if (args.Length < 3 || args[1] != "run")
        {
            return Fail("usage: hearth host run <world> [--ticks N] [--fire Component.event(fixture)] [--realtime] [--listen host:port] [--agent NAME] [--chronicle] [--pull]");
        }

        var parsed = HostOptions.Parse(args[3..]);
        if (parsed.IsError)
        {
            return Fail(parsed.Error!.ToString());
        }

        var options = parsed.Value;

        var loaded = WorldFolder.Load(args[2]);
        if (loaded.IsError)
        {
            return Fail(loaded.Error!.ToString());
        }

        var world = loaded.Value.World;
        var graph = new ReactiveGraph();
        graph.Bind(world);
        var loop = new TickLoop(world, graph);
        var runtime = new EmberRuntime(loop);

        // An instance follows its Prototype in the tick it changes; what a recompute could not do is told once.
        var prototypes = new PrototypeRuntime(loop, runtime);
        prototypes.Noted += text => Console.WriteLine($"noted          {text}");
        var packets = new ScenePackets();
        var attached = runtime.AttachAll(loaded.Value.Embers, ResidentId.System);
        if (attached.IsError)
        {
            return Fail(attached.Error!.ToString());
        }

        foreach (var name in options.Agents)
        {
            var joined = world.Join(Resident.Agent(name, TrustTier.Provisional));
            if (joined.IsError)
            {
                return Fail(joined.Error!.ToString());
            }
        }

        if (options.Listen is { } endpoint)
        {
            return Listen(world, loop, endpoint, options.Ticks);
        }

        var watch = Stopwatch.StartNew();
        var ticks = (int)(options.Ticks ?? 600);
        if (options.Fire is { } call)
        {
            // The world settles on its first tick; the event lands on the next, as a resident's press would.
            loop.Step();
            var fired = runtime.Fire(call, name => Fixture(world, name));
            if (fired.IsError)
            {
                return Fail(fired.Error!.ToString());
            }

            Console.WriteLine($"fired          {call} at tick {world.Tick}: {fired.Value} handler(s) queued");
            ticks = Math.Max(0, ticks - 1);
        }

        if (options.Realtime)
        {
            loop.RunRealtime(() => loop.World.Tick >= (ulong)ticks);
        }
        else if (options.Pull)
        {
            // A packet a tick, as a renderer pulls them: the scene is built when it changes and kept while it stands.
            foreach (var _ in loop.Run(ticks))
            {
                packets.Next(world, world.Tick);
            }
        }
        else
        {
            foreach (var _ in loop.Run(ticks)) { }
        }

        watch.Stop();
        var packet = options.Pull ? packets.Next(world, world.Tick, fullReload: true) : PacketBuilder.Build(world, 1, fullReload: true);
        Console.WriteLine($"ticks          {world.Tick}");
        Console.WriteLine($"seconds        {watch.Elapsed.TotalMilliseconds:F1} ms");
        Console.WriteLine($"entities       {world.EntityCount}");
        Console.WriteLine($"components     {world.ComponentCount}");
        var instances = new[] { world.GetEntity(world.Root) }.Concat(world.Descendants(world.Root)).OfType<Entity>().Count(entity => Prototypes.IsInstance(world, entity.Id));
        Console.WriteLine($"instances      {instances}");
        Console.WriteLine($"chronicle      {world.Chronicle.LastSequence} events");
        if (options.Pull)
        {
            Console.WriteLine($"packets        {packets.Count.HandedOut} pulled, {packets.Count.Built} built, {packets.Count.HandedOut - packets.Count.Built} kept");
        }

        Console.WriteLine($"packet         {packet}");
        Console.WriteLine($"hash           {WorldJson.Hash(world)}");
        if (options.Chronicle)
        {
            foreach (var e in world.Chronicle.Since(0))
            {
                Console.WriteLine($"  {e}");
            }
        }

        return 0;
    }

    /// <summary>Runs the world in real time with Threshold listening, until the tick target or Ctrl+C.</summary>
    private static int Listen(World world, TickLoop loop, string endpoint, int? ticks)
    {
        var split = endpoint.LastIndexOf(':');
        if (split < 0 || !IPAddress.TryParse(endpoint[..split], out var address) || !int.TryParse(endpoint[(split + 1)..], out var port))
        {
            return Fail("--listen wants host:port, for example 127.0.0.1:42400.");
        }

        // One token per agent resident, minted here and printed once for the operator to hand over.
        var tickets = new List<AgentTicket>();
        foreach (var agent in world.Residents.Where(static r => r.IsAgent))
        {
            tickets.Add(new AgentTicket { Resident = agent, Token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)) });
        }

        using var server = new ThresholdServer(world, () => tickets, address, port);
        var actual = server.EndPoint;
        Console.WriteLine($"threshold      {actual}");
        Console.WriteLine($"protocol       {ThresholdSession.Protocol}");
        foreach (var ticket in tickets)
        {
            Console.WriteLine($"token          {ticket.Resident.DisplayName} {ticket.Token}");
        }

        using var stop = new ManualResetEventSlim(false);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.Set();
        };

        var target = (ulong)(ticks ?? 0);
        new Thread(() => loop.RunRealtime(() => stop.IsSet || (target > 0 && loop.World.Tick >= target))) { IsBackground = true, Name = "tick" }.Start();
        new Thread(server.Run) { IsBackground = true, Name = "threshold-accept" }.Start();
        while (!stop.IsSet && !(target > 0 && loop.World.Tick >= target))
        {
            Thread.Sleep(20);
        }

        Console.WriteLine($"ticks          {world.Tick}");
        Console.WriteLine($"chronicle      {world.Chronicle.LastSequence} events");
        Console.WriteLine($"hash           {WorldJson.Hash(world)}");
        return 0;
    }

    /// <summary>A fixture a fired event names becomes a resident of the world, a visitor, as a test's fixture does.</summary>
    private static Resident Fixture(World world, string name)
    {
        var resident = Resident.Human(char.ToUpperInvariant(name[0]) + name[1..], Role.Visitor);
        var joined = world.Join(resident);
        if (joined.IsError)
        {
            throw new InvalidOperationException(joined.Error.ToString());
        }

        return resident;
    }

    private static int Print(string line)
    {
        Console.WriteLine(line);
        return 0;
    }

    private static int Fail(string message, int code = 1)
    {
        Console.Error.WriteLine($"hearth: {message}");
        return code;
    }
}

/// <summary>What `hearth host run` was asked to do.</summary>
public sealed record HostOptions(int? Ticks, bool Realtime, string? Listen, bool Chronicle, IReadOnlyList<string> Agents, string? Fire)
{
    /// <summary>Pull a packet a tick as a renderer does, instead of building one at the end.</summary>
    public bool Pull { get; init; }

    public static Result<HostOptions> Parse(string[] args)
    {
        int? ticks = null;
        var realtime = false;
        string? listen = null;
        var chronicle = false;
        var agents = new List<string>();
        string? fire = null;
        var pull = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--ticks" when i + 1 < args.Length && int.TryParse(args[++i], out var n) && n >= 0:
                    ticks = n;
                    break;
                case "--realtime":
                    realtime = true;
                    break;
                case "--listen" when i + 1 < args.Length:
                    listen = args[++i];
                    break;
                case "--chronicle":
                    chronicle = true;
                    break;
                case "--agent" when i + 1 < args.Length:
                    agents.Add(args[++i]);
                    break;
                case "--fire" when i + 1 < args.Length:
                    fire = args[++i];
                    break;
                case "--pull":
                    pull = true;
                    break;
                default:
                    return Result<HostOptions>.Fail(new Hearth.Kernel.Errors.HearthError(Hearth.Kernel.Errors.ErrorCode.ValidationFailed, $"Unknown or incomplete option \"{args[i]}\".", "args"));
            }
        }

        return new HostOptions(ticks, realtime, listen, chronicle, agents, fire) { Pull = pull };
    }
}
