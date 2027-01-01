using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// What a resident does with Prototypes and instances, each through the front door. A Prototype is marked, an
/// instance is placed, and an instance is edited through overrides; the <see cref="PrototypeRuntime"/> brings
/// each instance to the body its Prototype and its overrides say.
/// </summary>
public static class Prototypes
{
    public static bool IsPrototype(World world, ElementId entity) => world.GetEntity(entity) is { } element && element.Components.Any(id => world.GetComponent(id)?.SchemaName == PrototypeSchema.Name);

    public static bool IsInstance(World world, ElementId entity) => world.GetEntity(entity) is { } element && element.Components.Any(id => world.GetComponent(id)?.SchemaName == InstanceSchema.Name);

    /// <summary>The id an instance gives its copy of a source element: the same on every machine.</summary>
    public static ElementId Derived(ElementId instance, ElementId source) => Derivation.Of(instance, source);

    /// <summary>A Prototype's body as data.</summary>
    public static Result<BodyElement> ReadBody(World world, ElementId prototype) => Body.Read(world, prototype);

    /// <summary>What a Prototype is, with a version label: the hash of its body as data.</summary>
    public static Result<ContentHash> BodyHash(World world, ElementId prototype) => Body.Read(world, prototype).Map(Body.Hash);

    /// <summary>An instance's overrides, in the order they apply.</summary>
    public static IReadOnlyList<Override> Overrides(World world, ElementId instance) => world.GetEntity(instance) is { } entity
        ? [.. entity.Components.Select(id => world.GetComponent(id)).OfType<Component>().Where(static component => component.SchemaName == OverrideSchema.Name).Select(Override.Read)]
        : [];

    /// <summary>Marks an entity as a Prototype. Its body is the entity subtree under it.</summary>
    public static Result<CommitReceipt> Define(World world, ElementId entity, ResidentId actor, LayerId? layer = null) =>
        world.Commit(new AddComponent(entity, PrototypeSchema.Name, 1), actor, layer ?? LayerId.Session);

    /// <summary>Places an instance of a Prototype under a parent. Its body follows in the tick's intake, or with the next settle.</summary>
    public static Result<Entity> Instantiate(World world, ElementId prototype, ElementId parent, ResidentId actor, LayerId? layer = null, IReadOnlyDictionary<int, Value>? fields = null)
    {
        if (!IsPrototype(world, prototype))
        {
            return Result<Entity>.Fail(new HearthError(ErrorCode.NotFound, $"{prototype.ToShortString()} is not a Prototype.", "prototype"));
        }

        var id = ElementId.New();
        var placed = world.Commit(ChangeSet.Of(
            new AddEntity(parent, fields, id),
            new AddComponent(id, InstanceSchema.Name, 1, new Dictionary<int, Value> { [InstanceSchema.PrototypeField] = new RefValue(prototype) })), actor, layer ?? LayerId.Session);
        return placed.IsError ? Result<Entity>.Fail(placed.Error) : world.GetEntity(id)!;
    }

    /// <summary>
    /// Sets fields on the element of an instance's body at a path. A key is the entity's field by name, or a
    /// component's as <c>Toggle.isOn</c>. The override is the instance's own edit, in the session layer with it.
    /// </summary>
    public static Result<CommitReceipt> Set(World world, ElementId instance, string path, ResidentId actor, params (string Key, Value Value)[] fields)
    {
        if (fields.Length == 0)
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.ValidationFailed, "An override sets at least one field.", "fields"));
        }

        var wanted = Tagged(fields);
        var current = Overrides(world, instance).FirstOrDefault(edit => edit.Op == OverrideSchema.Set && edit.Path == path);
        return current is null
            ? world.Commit(new AddComponent(instance, OverrideSchema.Name, 1, Override.Setting(path, wanted).ToFields()), actor, LayerId.Session)
            : world.Commit(new SetField(current.Id, OverrideSchema.FieldsField, new MapValue(current.Fields.Entries.Where(pair => wanted.Entries.All(field => field.Key != pair.Key)).Concat(wanted.Entries))), actor, LayerId.Session);
    }

    /// <summary>Withdraws a field from the override that sets it on an element, and the override itself when it sets nothing more.</summary>
    public static Result<CommitReceipt> Unset(World world, ElementId instance, string path, string key, ResidentId actor, LayerId? layer = null)
    {
        var current = Overrides(world, instance).FirstOrDefault(edit => edit.Op == OverrideSchema.Set && edit.Path == path);
        if (current is null || !current.Fields.Entries.Any(pair => pair.Key == key))
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"No override sets {key} on {path}.", path));
        }

        var rest = current.Fields.Entries.Where(pair => pair.Key != key).ToArray();
        return rest.Length == 0
            ? world.Commit(new RemoveComponent(current.Id), actor, layer ?? LayerId.Session)
            : world.Commit(new SetField(current.Id, OverrideSchema.FieldsField, new MapValue(rest)), actor, layer ?? LayerId.Session);
    }

    /// <summary>Records that the element at a path is not in this instance.</summary>
    public static Result<CommitReceipt> Remove(World world, ElementId instance, string path, ResidentId actor, LayerId? layer = null) =>
        world.Commit(new AddComponent(instance, OverrideSchema.Name, 1, Override.Removing(path).ToFields()), actor, layer ?? LayerId.Session);

    /// <summary>Records that the element at a path hangs under another path, at an index; a negative index is the end.</summary>
    public static Result<CommitReceipt> Move(World world, ElementId instance, string path, string parent, int index, ResidentId actor, LayerId? layer = null) =>
        world.Commit(new AddComponent(instance, OverrideSchema.Name, 1, Override.Moving(path, parent, index).ToFields()), actor, layer ?? LayerId.Session);

    /// <summary>Records that an instance of a Prototype is placed under a socket, or a path, at an index.</summary>
    public static Result<CommitReceipt> Insert(World world, ElementId instance, string socket, ElementId prototype, ResidentId actor, LayerId? layer = null, int index = -1)
    {
        if (!IsPrototype(world, prototype))
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"{prototype.ToShortString()} is not a Prototype.", "prototype"));
        }

        return world.Commit(new AddComponent(instance, OverrideSchema.Name, 1, Override.Adding(socket, index, prototype).ToFields()), actor, layer ?? LayerId.Session);
    }

    /// <summary>Undoes an override, by the component that records it.</summary>
    public static Result<CommitReceipt> Undo(World world, ElementId edit, ResidentId actor, LayerId? layer = null) =>
        world.Commit(new RemoveComponent(edit), actor, layer ?? LayerId.Session);

    /// <summary>
    /// Pins an instance to its Prototype's body as it stands: the body is kept on the instance as text, and the
    /// instance follows that, not the Prototype, until it tracks again.
    /// </summary>
    public static Result<CommitReceipt> Pin(World world, ElementId instance, ResidentId actor, LayerId? layer = null)
    {
        var definition = Definition(world, instance);
        if (definition is null)
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"{instance.ToShortString()} is not an instance.", "instance"));
        }

        if (definition.Get<RefValue>(InstanceSchema.PrototypeField) is not { IsNone: false } from)
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"{instance.ToShortString()} names no Prototype to pin to.", "prototype"));
        }

        var body = Body.Read(world, from.Target);
        if (body.IsError)
        {
            return Result<CommitReceipt>.Fail(body.Error);
        }

        return world.Commit(ChangeSet.Of(
            new SetField(definition.Id, InstanceSchema.SnapshotField, new StringValue(Body.Write(body.Value))),
            new SetField(definition.Id, InstanceSchema.TrackingField, new BoolValue(false))), actor, layer ?? LayerId.Session);
    }

    /// <summary>Has an instance follow its Prototype again, letting go of its snapshot.</summary>
    public static Result<CommitReceipt> Track(World world, ElementId instance, ResidentId actor, LayerId? layer = null) =>
        Definition(world, instance) is not { } definition
            ? Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"{instance.ToShortString()} is not an instance.", "instance"))
            : world.Commit(ChangeSet.Of(
                new SetField(definition.Id, InstanceSchema.TrackingField, new BoolValue(true)),
                new SetField(definition.Id, InstanceSchema.SnapshotField, new StringValue(string.Empty))), actor, layer ?? LayerId.Session);

    private static MapValue Tagged((string Key, Value Value)[] fields) =>
        new(fields.Select(static field => new KeyValuePair<string, Value>(field.Key, new RawValue(field.Value.ToJson()))));

    /// <summary>The entity's <c>core.instance</c> component, or null when it is no instance.</summary>
    private static Component? Definition(World world, ElementId instance) => world.GetEntity(instance) is { } entity
        ? entity.Components.Select(id => world.GetComponent(id)).FirstOrDefault(component => component?.SchemaName == InstanceSchema.Name)
        : null;
}
