using System.Diagnostics;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Presentation;

namespace Hearth.Benchmarks;

/// <summary>
/// Hearth-side micro-benchmarks. Every number is what this machine did, with the machine named.
/// Method: warm up, then many batches of the operation; report the median batch as the cost per
/// operation, and the 95th percentile so a tail is visible. Release build, no debugger.
/// </summary>
public static class Program
{
    private const int Batches = 21;

    public static int Main(string[] args)
    {
        var quick = args.Contains("--quick", StringComparer.Ordinal);
        Header();

        // 1. An idle world ticks with zero signal evaluations and costs almost nothing.
        var world = WorldJson.Parse(File.ReadAllText(Path.Combine(Root(), "corpus", "worlds", "first-light", "world.body.json"))).Value;
        var graph = new ReactiveGraph();
        graph.Bind(world);
        var loop = new TickLoop(world, graph);
        var idleBefore = graph.Nodes.Sum(static n => n.Evaluations);
        Bench("tick, idle world (60 Hz budget 16.67 ms)", quick ? 2_000 : 60_000, n =>
        {
            foreach (var _ in loop.Run(n)) { }
        });
        var idleAfter = graph.Nodes.Sum(static n => n.Evaluations);
        Count("evaluations per idle tick (0 expected)", (idleAfter - idleBefore) / (double)(quick ? 2_000 : 60_000) / (3 + Batches));

        // 2. Cost per dirty signal: a chain of 50 nodes, one root change.
        var chain = Chain(50);
        var chainBefore = chain.Nodes.Sum(static n => n.Evaluations);
        var chainRuns = quick ? 2_000 : 50_000;
        Bench("signal chain of 50, one root change", chainRuns, n =>
        {
            for (var i = 0; i < n; i++)
            {
                chain.Root.Bump();
                chain.Graph.Invalidate(chain.Root);
                chain.Graph.Evaluate();
            }
        });
        var chainAfter = chain.Nodes.Sum(static n => n.Evaluations);
        Count("evaluations per chain change (root + 50 nodes, 51 expected)", (chainAfter - chainBefore) / (double)(3 + Batches) / chainRuns);

        // 3. Cost per dirty signal across a wide fan-out: 1,000 leaves from one root.
        var fan = Fan(1_000);
        var fanBefore = fan.Nodes.Sum(static n => n.Evaluations);
        var fanRuns = quick ? 500 : 5_000;
        Bench("fan-out to 1,000 leaves, one root change", fanRuns, n =>
        {
            for (var i = 0; i < n; i++)
            {
                fan.Root.Bump();
                fan.Graph.Invalidate(fan.Root);
                fan.Graph.Evaluate();
            }
        });
        var fanAfter = fan.Nodes.Sum(static n => n.Evaluations);
        Count("evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)", (fanAfter - fanBefore) / (double)(3 + Batches) / fanRuns);

        // 4. Packet build.
        var packetWorld = Scene(quick ? 500 : 2_000);
        Bench($"render packet build, {packetWorld.Item2} draws", quick ? 500 : 200, n =>
        {
            for (var i = 0; i < n; i++)
            {
                PacketBuilder.Build(packetWorld.Item1, (ulong)i).ToArray();
            }
        });

        // Built alone, so the encoding does not hide what a still scene saves.
        Bench($"render packet build alone, {packetWorld.Item2} draws", quick ? 500 : 200, n =>
        {
            for (var i = 0; i < n; i++)
            {
                PacketBuilder.Build(packetWorld.Item1, (ulong)i);
            }
        });

        var still = new ScenePackets();
        Bench($"packet from a still scene, {packetWorld.Item2} draws kept", quick ? 50_000 : 1_000_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                still.Next(packetWorld.Item1, (ulong)i);
            }
        });

        // 5. Chronicle append throughput.
        var chronicle = new Chronicle();
        var actor = Resident.Human("Mira", Role.Maker);
        var target = ElementId.New();
        Bench("chronicle append", quick ? 50_000 : 1_000_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                chronicle.Append(new ChronicleEvent { Tick = 1, Actor = actor.Id, Layer = LayerId.Session, Kind = OpKind.Notice, Target = target, Batch = Guid.NewGuid(), Note = "n" });
            }
        });

        // 6. The two hashes of N entities: the text's digest, the state's trie from scratch, after one change, and with nothing changed.
        var hashWorld = Scene(quick ? 500 : 2_000).Item1;
        Bench($"canonical document digest, {hashWorld.EntityCount} entities", quick ? 100 : 200, n =>
        {
            for (var i = 0; i < n; i++)
            {
                WorldJson.DocumentHash(hashWorld);
            }
        });

        Bench($"content hash from scratch, {hashWorld.EntityCount} entities", quick ? 100 : 200, n =>
        {
            for (var i = 0; i < n; i++)
            {
                hashWorld.ContentHashFromScratch();
            }
        });

        var hashMaker = Resident.Human("Mira", Role.Maker);
        hashWorld.Join(hashMaker);
        var hashTarget = hashWorld.Descendants(hashWorld.Root).Skip(quick ? 100 : 400).First();
        Bench("content hash after one field changes", quick ? 5_000 : 100_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                hashWorld.Commit(new SetField(hashTarget.Id, EntitySchema.PositionField, new VectorValue(i, 0, 0)), hashMaker.Id, LayerId.Session);
                _ = hashWorld.ContentHash;
            }
        });

        Bench("content hash read with nothing changed", quick ? 50_000 : 1_000_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                _ = hashWorld.ContentHash;
            }
        });

        // 7. World commit through the front door.
        var commitWorld = WorldJson.Parse(File.ReadAllText(Path.Combine(Root(), "corpus", "worlds", "first-light", "world.body.json"))).Value;
        var maker = Resident.Human("Mira", Role.Maker);
        commitWorld.Join(maker);
        var lamp = commitWorld.GetEntity(ElementId.Parse("018bcfe5680000000000000000000005"))!;
        var tick = 0ul;
        Bench("World.Commit, one field through the front door", quick ? 5_000 : 100_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                commitWorld.Tick = ++tick;
                commitWorld.Commit(new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(i, 0, 0)), maker.Id, LayerId.Session);
            }
        });

        // 8. Replication envelope round trip.
        var ev = new Replication.EventFrame(1, 1, 1, 1, Replication.EventOp.SetField, 2, 4, """[1,2,3]"""u8.ToArray(), """[4,5,6]"""u8.ToArray(), "moved"u8.ToArray(), 3);
        var encoded = ev.ToArray();
        Bench("replication event encode+decode", quick ? 50_000 : 1_000_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                Replication.EventFrame.TryRead(encoded, out _, out _, out _);
            }
        });

        // 9. Kindling parse+print of the Door vector.
        var door = File.ReadAllText(Path.Combine(Root(), "specs", "kindling", "vectors", "door.kindling"));
        Bench("Kindling parse+print, Door vector", quick ? 2_000 : 20_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                Kindling.Printer.Print(Kindling.Parser.Parse(door).Value);
            }
        });

        // 10. The same Door compiled from Kindling: a cold compile, an attach, a tick while it eases, and idle.
        var doorHash = ContentHash.Of(door);
        Bench("compile the Door Ember from Kindling, cold", 1, _ =>
        {
            EmberCompiler.Drop(doorHash);
            if (EmberCompiler.Compile(door).IsError)
            {
                throw new InvalidOperationException("The Door vector did not compile.");
            }
        });

        var doorWorld = World.Create();
        var doorMaker = Resident.Human("Mira", Role.Maker);
        doorWorld.Join(doorMaker);
        var doorLoop = new TickLoop(doorWorld, new ReactiveGraph());
        var doorRuntime = new EmberRuntime(doorLoop);
        var doorProgram = EmberCompiler.Compile(door).Value;
        var attaches = quick ? 20 : 100;
        Bench("attach a Door Ember to a new entity", attaches, n =>
        {
            for (var i = 0; i < n; i++)
            {
                var owner = doorWorld.Commit(new AddEntity(doorWorld.Root, Name: "Door"), doorMaker.Id, LayerId.Session).Value.CreatedEntities[0];
                doorWorld.Commit(new AddEntity(owner, Name: "Leaf"), doorMaker.Id, LayerId.Session);
                if (doorRuntime.Attach(doorProgram, owner, doorMaker.Id).IsError)
                {
                    throw new InvalidOperationException("The Door did not attach.");
                }
            }
        });

        // One door opens and closes: 80 ticks, of which 72 have the smooth node, two signals and the drive at work.
        var one = doorRuntime.Instances[0];
        var open = doorProgram.FieldIds["open"];
        var easingBefore = one.Nodes.Sum(static n => n.Evaluations);
        var cycle = Bench("one Door opening then closing, 80 ticks", 1, _ =>
        {
            for (var half = 0; half < 2; half++)
            {
                doorWorld.Commit(new SetField(one.Component, open, new BoolValue(half == 0)), doorMaker.Id, LayerId.Session);
                foreach (var __ in doorLoop.Run(40)) { }
            }
        });
        var easingAfter = one.Nodes.Sum(static n => n.Evaluations);
        Count("evaluations per tick while one Door eases", (easingAfter - easingBefore) / (double)(3 + Batches) / 80.0);
        Count("us per tick while one Door eases", cycle / 1_000.0 / 80.0);

        var idleDoorsBefore = doorRuntime.Instances.Sum(static i => i.Nodes.Sum(static n => n.Evaluations));
        var idleDoors = quick ? 2_000 : 20_000;
        Bench($"tick, {doorRuntime.Instances.Count:N0} idle Doors attached", idleDoors, n =>
        {
            foreach (var _ in doorLoop.Run(n)) { }
        });
        var idleDoorsAfter = doorRuntime.Instances.Sum(static i => i.Nodes.Sum(static n => n.Evaluations));
        Count("evaluations per idle tick, Doors attached (0 expected)", (idleDoorsAfter - idleDoorsBefore) / (double)(3 + Batches) / idleDoors);

        // 11. Statements, handlers and functions: one press on a Knock stand-in runs the Door's handler and
        // its functions, and the Door's own test builds a world, attaches the Ember and runs a tick.
        var knocked = doorWorld.Commit(new AddEntity(doorWorld.Root, Name: "Door"), doorMaker.Id, LayerId.Session).Value.CreatedEntities[0];
        var standIn = doorWorld.Schemas.Register(new Schema
        {
            Name = "hearth.doors.Knock",
            Major = 1,
            Minor = 0,
            Fields = [],
            Events = [new PortDef { Id = 1, Name = "pressed", Params = new Dictionary<string, string> { ["who"] = FieldType.RefToResident().ToCanonicalString() } }],
        });
        if (standIn.IsError)
        {
            throw new InvalidOperationException(standIn.Error.ToString());
        }

        var knock = doorWorld.Commit(new AddComponent(knocked, "hearth.doors.Knock", 1), doorMaker.Id, LayerId.Session).Value.CreatedComponents[0];
        var bound = doorRuntime.Attach(doorProgram, knocked, doorMaker.Id);
        // The Proximity handler and the drive to a Leaf that is not there stay dormant; the Knock handler must have bound.
        if (bound.IsError || bound.Value.Dormant.Any(static e => e.Path!.StartsWith("Knock", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(bound.IsError ? bound.Error.ToString() : "The Knock handler did not bind: " + string.Join("; ", bound.Value.Dormant.Select(static e => e.Message)));
        }

        var alice = Resident.Human("Alice", Role.Visitor);
        doorWorld.Join(alice);
        var presses = quick ? 2_000 : 20_000;
        var pressed = Bench("one tick with a handler run: Knock.pressed(alice) toggles the Door", presses, n =>
        {
            for (var i = 0; i < n; i++)
            {
                doorRuntime.Raise(knock, "pressed", [Slot.Of(alice.Id.Id)]);
                doorLoop.Step();
            }
        });
        Count("us per handler run, with its tick", pressed / 1_000.0);

        var tests = quick ? 50 : 500;
        var tested = Bench("the Door's own test, in a world of its own", tests, n =>
        {
            for (var i = 0; i < n; i++)
            {
                if (!EmberTestRunner.Run(doorProgram).PassedAll)
                {
                    throw new InvalidOperationException("The Door's test failed.");
                }
            }
        });
        Count("us per run of the Door's test", tested / 1_000.0);

        // 12. Context values: a use is one graph edge. Idle ticks with readers attached scan nothing and
        // evaluate nothing, a change elsewhere in the world's shape costs one settle pass over the
        // readers, and a new value under the name costs one evaluation per reader.
        var trimProgram = EmberCompiler.Compile("""
            pack hearth.outfits

            ember Trim {
              signal accent: Color = use outfit.accent
            }
            """);
        if (trimProgram.IsError)
        {
            throw new InvalidOperationException(trimProgram.Error.ToString());
        }

        var outfitWorld = World.Create();
        var outfitMaker = Resident.Human("Mira", Role.Maker);
        outfitWorld.Join(outfitMaker);
        var outfitLoop = new TickLoop(outfitWorld, new ReactiveGraph());
        var outfitRuntime = new EmberRuntime(outfitLoop);
        var outfitBody = outfitWorld.Commit(new AddEntity(outfitWorld.Root, Name: "Body"), outfitMaker.Id, LayerId.Session).Value.CreatedEntities[0];
        outfitWorld.Commit(new ProvideContext(outfitBody, "outfit.accent", new ColorValue(1, 0, 0, 1)), outfitMaker.Id, LayerId.Session);
        var readers = quick ? 400 : 2_400;
        for (var i = 0; i < readers; i++)
        {
            var jacket = outfitWorld.Commit(new AddEntity(outfitBody, Name: "Jacket"), outfitMaker.Id, LayerId.Session).Value.CreatedEntities[0];
            var attached = outfitRuntime.Attach(trimProgram.Value, jacket, outfitMaker.Id);
            if (attached.IsError || attached.Value.Dormant.Count != 0)
            {
                throw new InvalidOperationException(attached.IsError ? attached.Error.ToString() : attached.Value.Dormant[0].ToString());
            }
        }

        outfitLoop.Step();
        var outfitIdleBefore = outfitLoop.Graph.Nodes.Sum(static n => n.Evaluations);
        var idleOutfit = Bench($"tick, {readers:N0} Embers reading a context value, idle", 5_000, n =>
        {
            for (var i = 0; i < n; i++)
            {
                outfitLoop.Step();
            }
        });
        Count("evaluations per idle tick, context readers attached (0 expected)", (outfitLoop.Graph.Nodes.Sum(static n => n.Evaluations) - outfitIdleBefore) / (double)(3 + Batches) / 5_000);

        // An entity added and removed elsewhere moves no binding, but every reader is settled once a tick.
        var settled = Bench("tick after an entity is added elsewhere: one settle pass over the readers", quick ? 200 : 500, n =>
        {
            for (var i = 0; i < n; i++)
            {
                var hat = outfitWorld.Commit(new AddEntity(outfitWorld.Root, Name: "Hat"), outfitMaker.Id, LayerId.Session).Value.CreatedEntities[0];
                outfitWorld.Commit(new RemoveEntity(hat), outfitMaker.Id, LayerId.Session);
                outfitLoop.Step();
            }
        });
        Count("us per settle pass over the readers, with its tick", settled / 1_000.0);

        // Each iteration evaluates every reader once, so the count is kept to what a few seconds buy.
        var recoloured = Bench("tick after a new value under the provided name: one evaluation per reader", quick ? 200 : 500, n =>
        {
            for (var i = 0; i < n; i++)
            {
                outfitWorld.Commit(new ProvideContext(outfitBody, "outfit.accent", new ColorValue(0, i % 2, 0, 1)), outfitMaker.Id, LayerId.Session);
                outfitLoop.Step();
            }
        });
        Count("us per rebind tick, with its commit", recoloured / 1_000.0);
        outfitWorld.Commit(new ProvideContext(outfitBody, "outfit.accent", new ColorValue(0, 0, 1, 1)), outfitMaker.Id, LayerId.Session);
        Count("evaluations in a rebind tick (one per reader expected)", outfitLoop.Step().Evaluations);

        // 13. Collections: a body's add lands as one item change whatever the list's length. The built-in
        // gives a new value, so the add copies the list; the front door plans the whole value again; and
        // the chronicle keeps that whole value before and after, which sets the run counts here.
        foreach (var size in new[] { 8, 64 })
        {
            var trayProgram = EmberCompiler.Compile($$"""
                pack hearth.trays

                ember Tray {
                  state items: List(Int) = [{{string.Join(", ", Enumerable.Range(1, size))}}]
                  event receive(number: Int)
                  event take
                  on receive(number) -> items := add(items, number)
                  on take -> items := removeAt(items, 0)
                }
                """);
            if (trayProgram.IsError)
            {
                throw new InvalidOperationException(trayProgram.Error.ToString());
            }

            var trayWorld = World.Create();
            var trayMaker = Resident.Human("Mira", Role.Maker);
            trayWorld.Join(trayMaker);
            var trayLoop = new TickLoop(trayWorld, new ReactiveGraph());
            var trayRuntime = new EmberRuntime(trayLoop);
            var trayEntity = trayWorld.Commit(new AddEntity(trayWorld.Root, Name: "Tray"), trayMaker.Id, LayerId.Session).Value.CreatedEntities[0];
            var tray = trayRuntime.Attach(trayProgram.Value, trayEntity, trayMaker.Id).Value.Component;
            trayLoop.Step();
            var runs = quick ? 60 : 150;
            var handled = Bench($"one tick with a handler run: add to a list of {size}, or remove its first", runs, n =>
            {
                for (var i = 0; i < n; i++)
                {
                    trayRuntime.Raise(tray, "receive", [Slot.Of(7L)]);
                    trayLoop.Step();
                    trayRuntime.Raise(tray, "take", default);
                    trayLoop.Step();
                }
            });
            Count($"us per handler run on a list of {size}, with its tick (add or remove)", handled / 2_000.0);

            var trayField = trayProgram.Value.FieldIds["items"];
            var landed = Bench($"World.Commit, one item change on a list of {size}", runs, n =>
            {
                for (var i = 0; i < n; i++)
                {
                    trayWorld.Commit(new AppendItem(tray, trayField, new IntValue(7)), trayMaker.Id, LayerId.Session);
                    trayWorld.Commit(new RemoveItemAt(tray, trayField, 0), trayMaker.Id, LayerId.Session);
                }
            });
            Count($"us per item change on a list of {size}, through the front door", landed / 2_000.0);
        }

        Console.WriteLine();
        Console.WriteLine("Numbers are from this machine only. No charter target is claimed met by them.");
        return 0;
    }

    private static void Header()
    {
        Console.WriteLine("Hearth benchmarks");
        Console.WriteLine($"  date        {DateTime.UtcNow:yyyy-MM-dd}");
        Console.WriteLine($"  runtime     .NET {Environment.Version}");
        Console.WriteLine($"  os          {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
        Console.WriteLine($"  cpu         {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "unknown"}");
        Console.WriteLine($"  cores       {Environment.ProcessorCount} logical");
        Console.WriteLine($"  build       {(Debugger.IsAttached ? "debugger attached (numbers not valid)" : "release, no debugger")}");
        var gc = GC.GetConfigurationVariables().TryGetValue("Concurrent", out var concurrent) ? $"concurrent={concurrent}" : "workstation";
        Console.WriteLine($"  gc          {gc}, server={GCSettings.IsServerGC}");
        Console.WriteLine();
    }

    /// <summary>Times a body and reports it. Returns the median cost of one inner operation, in nanoseconds.</summary>
    private static double Bench(string what, int inner, Action<int> body)
    {
        // Warm up: JIT everything the body touches.
        for (var i = 0; i < 3; i++)
        {
            body(inner);
        }

        var samples = new double[Batches];
        for (var b = 0; b < Batches; b++)
        {
            var watch = Stopwatch.StartNew();
            body(inner);
            watch.Stop();
            samples[b] = watch.Elapsed.TotalMilliseconds * 1_000_000 / inner;
        }

        Array.Sort(samples);
        var median = samples[Batches / 2];
        var p95 = samples[(int)(Batches * 0.95)];
        Report(what, median, p95, inner);
        return median;
    }

    private static void Count(string what, double value) => Console.WriteLine($"  {what,-52} {value,10:0.000} count");

    private static void Report(string what, double median, double? p95 = null, int? inner = null)
    {
        var unit = median >= 1_000_000 ? "ms" : median >= 1_000 ? "us" : "ns";
        static double Scale(double v, string u) => u == "ms" ? v / 1_000_000 : u == "us" ? v / 1_000 : v;
        var detail = inner is null ? string.Empty : $"   ({inner:N0} per batch)";
        Console.WriteLine($"  {what,-52} {Scale(median, unit),10:0.00} {unit}{(p95 is null ? " average" : " median")}{(p95 is null ? string.Empty : $"   {Scale(p95.Value, unit),10:0.00} {unit} p95")}{detail}");
    }

    private sealed class SourceNode(string name) : SignalNode(name)
    {
        public double Value { get; set; }

        public void Bump() => Value++;

        protected override void Evaluate()
        {
        }
    }

    /// <summary>A node that sums its inputs. Counts its evaluations so a benchmark reports what ran, not what was assumed.</summary>
    private sealed class SumNode(string name) : SignalNode(name)
    {
        private readonly List<SignalNode> _inputs = [];

        public double Value { get; private set; }

        public SumNode Depends(params SignalNode[] nodes)
        {
            DependsOn(nodes);
            _inputs.AddRange(nodes);
            return this;
        }

        private static double ValueOf(SignalNode n) => n switch
        {
            SumNode s => s.Value,
            SourceNode r => r.Value,
            _ => 0,
        };

        protected override void Evaluate() => Value = _inputs.Sum(ValueOf);
    }

    private static (SourceNode Root, ReactiveGraph Graph, SignalNode[] Nodes) Chain(int length)
    {
        var graph = new ReactiveGraph();
        var root = new SourceNode("root");
        graph.Add(root);
        var nodes = new List<SignalNode> { root };
        SumNode previous = null!;
        for (var i = 0; i < length; i++)
        {
            var node = new SumNode($"n{i}").Depends(previous ?? (SignalNode)root);
            graph.Add(node);
            nodes.Add(node);
            previous = node;
        }

        graph.Evaluate();
        return (root, graph, nodes.ToArray());
    }

    private static (SourceNode Root, ReactiveGraph Graph, SignalNode[] Nodes) Fan(int leaves)
    {
        var graph = new ReactiveGraph();
        var root = new SourceNode("root");
        graph.Add(root);
        var nodes = new List<SignalNode> { root };
        for (var i = 0; i < leaves; i++)
        {
            var leaf = new SumNode($"leaf{i}").Depends(root);
            graph.Add(leaf);
            nodes.Add(leaf);
        }

        graph.Evaluate();
        return (root, graph, nodes.ToArray());
    }

    /// <summary>A world with N entities under the room, each carrying a mesh: a scene of N draws.</summary>
    private static (World, int) Scene(int draws)
    {
        var world = WorldJson.Parse(File.ReadAllText(Path.Combine(Root(), "corpus", "worlds", "first-light", "world.body.json"))).Value;
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var room = world.GetEntity(ElementId.Parse("018bcfe5680000000000000000000002"))!;
        var meshId = 1;
        var set = new List<Change>();
        for (var i = 0; i < draws; i++)
        {
            set.Add(new AddEntity(room.Id, Name: $"Chair {i}", Fields: new Dictionary<int, Value> { [EntitySchema.PositionField] = new VectorValue(i % 50, 0, i / 50) }));
        }

        var receipt = world.Commit(ChangeSet.Of(set), maker.Id, LayerId.Session);
        var components = new List<Change>();
        foreach (var id in receipt.Value.CreatedEntities)
        {
            components.Add(new AddComponent(id, MeshSchema.Name, 1, new Dictionary<int, Value> { [meshId] = new AssetValue(ContentHash.Of("bench/mesh"), "hmesh") }));
        }

        world.Commit(ChangeSet.Of(components), maker.Id, LayerId.Session);
        return (world, draws + 3);
    }

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Hearth.slnx not found");
    }
}
