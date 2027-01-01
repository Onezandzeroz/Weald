using Hearth.Kernel.Embers;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>
/// The Door's world in the corpus: a world folder carries the Kindling it runs, loads to a frozen hash,
/// its Ember runs on the component the world saved, and a knock turns the leaf as the Door's own test says.
/// </summary>
public class DoorWorldTests
{
    private static string Folder => TestRepo.CorpusPath("worlds", "door-world");

    private static readonly ElementId Leaf = ElementId.Parse("018d0a11000000000000000000000004");

    private static readonly ElementId Knock = ElementId.Parse("018d0a11000000000000000000000011");

    private const double OpenAngle = 1.6580627893946132;

    private static (World World, TickLoop Loop, EmberRuntime Runtime, EmberInstance Door) BringUp()
    {
        var loaded = WorldFolder.Load(Folder);
        Assert.True(loaded.IsOk, loaded.IsError ? loaded.Error.ToString() : "ok");
        var world = loaded.Value.World;
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var attached = runtime.AttachAll(loaded.Value.Embers, ResidentId.System);
        Assert.True(attached.IsOk, attached.IsError ? attached.Error.ToString() : "ok");
        return (world, loop, runtime, Assert.Single(attached.Value));
    }

    private static QuaternionValue LeafRotation(World world) => Assert.IsType<QuaternionValue>(world.GetEntity(Leaf)!.Fields.Get(7));

    private static Resident Fixture(World world, string name)
    {
        var resident = Resident.Human(char.ToUpperInvariant(name[0]) + name[1..], Role.Visitor);
        Assert.True(world.Join(resident).IsOk);
        return resident;
    }

    private static void Ticks(TickLoop loop, int count)
    {
        foreach (var _ in loop.Run(count))
        {
        }
    }

    [Fact]
    public void The_door_world_loads_and_hashes_to_its_frozen_hash()
    {
        var loaded = WorldFolder.Load(Folder);
        Assert.True(loaded.IsOk, loaded.IsError ? loaded.Error.ToString() : "ok");

        var world = loaded.Value.World;
        Assert.Equal("Door World", world.Name);
        Assert.Equal(["Door World", "Room", "Door", "Leaf"], world.Descendants(world.Root).Select(static e => e.Name).ToArray());
        Assert.Equal(2, world.Descendants(world.Root).Sum(static e => e.Components.Count));
        Assert.Equal(["hearth.doors.Door"], loaded.Value.Embers.Select(static p => p.Schema.Name).ToArray());
        Assert.Equal(WorldFolder.FrozenHash(Folder), WorldJson.DocumentHash(world).ToString());

        // The state's own hash is pinned too: it is the identity of the state, and a change in how it is taken is a change every saved session would see.
        Assert.Equal("45ca220a74e8390f090673d73b0856f1202b9b3117106f442c794714ace15a39", WorldJson.Hash(world).ToString());
        Assert.Equal(WorldJson.Hash(world), world.ContentHashFromScratch());
    }

    [Fact]
    public void The_worlds_kindling_is_the_reference_door_byte_for_byte()
    {
        Assert.Equal(
            File.ReadAllText(TestRepo.SpecPath("kindling", "vectors", "door.kindling")),
            File.ReadAllText(Path.Combine(Folder, "kindling", "door.kindling")));
    }

    [Fact]
    public void The_ember_adopts_the_component_the_world_saved_and_binds_what_the_world_carries()
    {
        var (world, _, _, door) = BringUp();

        // The Ember runs on the saved component, so the world holds one Door, not a second beside it.
        Assert.Equal("018d0a11000000000000000000000010", door.Component.ToString());
        Assert.Equal(2, world.Descendants(world.Root).Sum(static e => e.Components.Count));
        Assert.Equal(new AngleValue(OpenAngle), world.GetComponent(door.Component)!.Fields.Get(door.Program.FieldIds["openAngle"]));

        // The Knock is there and its handler is bound; the Proximity is not, and only that stays dormant.
        Assert.True(world.GetComponent(Knock) is not null);
        Assert.Contains(door.Dormant, static e => e.Path!.StartsWith("Proximity", StringComparison.Ordinal));
        Assert.DoesNotContain(door.Dormant, static e => e.Path!.StartsWith("Knock", StringComparison.Ordinal) || e.Path!.StartsWith("Leaf", StringComparison.Ordinal));
    }

    [Fact]
    public void The_doors_own_tests_pass_in_the_corpus_gate()
    {
        var loaded = WorldFolder.Load(Folder);
        Assert.True(loaded.IsOk, loaded.IsError ? loaded.Error.ToString() : "ok");

        var report = EmberTestRunner.Run(Assert.Single(loaded.Value.Embers));
        Assert.True(report.PassedAll, string.Join(Environment.NewLine, report.Failures.Select(static f => f.ToString())));
        Assert.Equal(1, report.Run);
    }

    [Fact]
    public void A_knock_turns_the_leaf_to_95_degrees_over_36_ticks_and_it_stays_there()
    {
        var (world, loop, runtime, door) = BringUp();
        var component = world.GetComponent(door.Component)!;
        loop.Step();
        var alice = Fixture(world, "alice");

        // The press lands on the next tick, and the leaf eases to the open angle in openTime: 36 ticks at 60 Hz.
        Assert.Equal(1, runtime.Fire("Knock.pressed(alice)", _ => alice).Value);
        Ticks(loop, 37);
        // A turn of the open angle about the up axis: a quaternion of half that angle on y.
        var turned = LeafRotation(world);
        Assert.Equal(0, turned.X, 6);
        Assert.Equal(0, turned.Z, 6);
        Assert.Equal(OpenAngle, 2 * Math.Atan2(turned.Y, turned.W), 6);
        Assert.Equal(new BoolValue(true), component.Fields.Get(door.Program.FieldIds["open"]));
        Assert.Equal(new RefValue(alice.Id.Id), component.Fields.Get(door.Program.FieldIds["lastUser"]));
        Assert.Equal(new BoolValue(true), component.Fields.Get(door.Program.FieldIds["isOpen"]));
        Assert.Equal(new StringValue(string.Empty), component.Fields.Get(door.Program.FieldIds["status"]));

        // Nothing moves after that: a settled Door writes nothing more.
        var settled = world.Chronicle.LastSequence;
        Ticks(loop, 120 - 38);
        Assert.Equal(settled, world.Chronicle.LastSequence);
        Assert.Equal(turned, LeafRotation(world));
    }
}
