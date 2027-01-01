using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>
/// A world with one entity and an Ember attached to it, and the calls a test of a running Ember makes:
/// ticks, a field read or set, a raised event, and the notices so far.
/// </summary>
internal static class EmberRig
{
    internal sealed record Rig(World World, Resident Actor, Entity Subject, TickLoop Loop, EmberRuntime Runtime, EmberInstance Instance, CompiledEmber Program);

    /// <summary>A world with one entity, and the Ember attached to it. A sibling with one event is put there first when one is named.</summary>
    internal static Rig RigFor(string source, WorldPolicy? policy = null, (string ShortName, string Event, (string Name, string Type)? Parameter)? sibling = null, Role role = Role.Maker)
    {
        var world = World.Create(policy: policy);
        var actor = Resident.Human("Mira", role);
        world.Join(actor);
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var subject = world.Commit(new AddEntity(world.Root, Name: "Subject"), ResidentId.System, LayerId.Session).Value.CreatedEntities[0];

        if (sibling is { } needed)
        {
            var schema = $"hearth.test.{needed.ShortName}";
            var registered = world.Schemas.Register(new Schema
            {
                Name = schema,
                Major = 1,
                Minor = 0,
                Fields = [],
                Events = [new PortDef { Id = 1, Name = needed.Event, Params = needed.Parameter is { } p ? new Dictionary<string, string> { [p.Name] = p.Type } : new Dictionary<string, string>() }],
            });
            Assert.True(registered.IsOk, registered.IsError ? registered.Error.ToString() : "ok");
            var added = world.Commit(new AddComponent(subject, schema, 1), ResidentId.System, LayerId.Session);
            Assert.True(added.IsOk, added.ToString());
        }

        var compiled = EmberCompiler.Compile(source);
        Assert.True(compiled.IsOk, compiled.IsError ? compiled.Error.ToString() : "ok");
        var attached = runtime.Attach(compiled.Value, subject, actor.Id);
        Assert.True(attached.IsOk, attached.IsError ? attached.Error.ToString() : "ok");
        return new Rig(world, actor, world.GetEntity(subject)!, loop, runtime, attached.Value, compiled.Value);
    }

    /// <summary>Runs the loop for a number of ticks. The loop's Run is lazy, so it is enumerated here.</summary>
    internal static void Ticks(Rig rig, int count)
    {
        foreach (var _ in rig.Loop.Run(count))
        {
        }
    }

    internal static Value? Field(Rig rig, string name) => rig.World.GetComponent(rig.Instance.Component)?.Fields.Get(rig.Instance.Program.FieldIds[name]);

    internal static void Set(Rig rig, string name, Value value) =>
        Assert.True(rig.World.Commit(new SetField(rig.Instance.Component, rig.Instance.Program.FieldIds[name], value), rig.Actor.Id, LayerId.Session).IsOk);

    /// <summary>Raises one of the Ember's own events and runs one tick, which is when its handlers run and their writes land.</summary>
    internal static void Raise(Rig rig, string eventName, params Slot[] arguments)
    {
        rig.Runtime.Raise(rig.Instance.Component, eventName, arguments);
        rig.Loop.Step();
    }

    internal static IReadOnlyList<string> Notices(Rig rig) =>
        [.. rig.World.Chronicle.Since(0).Where(static e => e.Kind == OpKind.Notice).Select(static e => e.Note ?? string.Empty)];

    /// <summary>The text on the Ember's status field, or empty where it holds nothing.</summary>
    internal static string Status(Rig rig) => Field(rig, "status") is StringValue text ? text.Item : string.Empty;
}
