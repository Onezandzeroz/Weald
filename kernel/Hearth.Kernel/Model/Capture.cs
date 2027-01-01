using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// What the front door does with a resident's change inside an instance. A field write there is an override on the
/// instance and lands as well, so it shows at once; a removal or a move is an override as well; what no override
/// can say, a bare element added under an instance, is refused with the reason. The system's changes pass untouched.
/// </summary>
internal static class Capture
{
    /// <summary>
    /// Rewrites a set so that each edit inside an instance is kept as an override on that instance. The same set
    /// comes back when nothing needed it, so an ordinary commit allocates nothing.
    /// </summary>
    public static Result<ChangeSet> Rewrite(World world, ChangeSet set)
    {
        List<Change>? changes = null;
        for (var i = 0; i < set.Changes.Count; i++)
        {
            var change = set.Changes[i];
            var rewritten = Rewrite(world, change);
            if (rewritten.IsError)
            {
                return Result<ChangeSet>.Fail(rewritten.Error);
            }

            if (rewritten.Value.Length != 1 || !ReferenceEquals(rewritten.Value[0], change))
            {
                changes ??= [.. set.Changes.Take(i)];
            }

            changes?.AddRange(rewritten.Value);
        }

        return changes is null ? set : ChangeSet.Of(changes.ToArray());
    }

    private static Result<Change[]> Rewrite(World world, Change change) => change switch
    {
        SetField set => Field(world, set),
        RemoveEntity removal => Removal(world, removal),
        RemoveComponent removal => Component(world, removal),
        AddComponent component when component.SchemaName is InstanceSchema.Name or OverrideSchema.Name => Pass(component),
        AddComponent component => Addition(world, component.Entity, component, "attach it to the Prototype"),
        AddEntity addition => Addition(world, addition.Parent, addition, "add it through a socket"),
        _ => Other(world, change),
    };

    private static Result<Change[]> Pass(Change change) => Result<Change[]>.Ok([change]);

    private static Result<Change[]> Pair(Change first, Change second) => Result<Change[]>.Ok([first, second]);

    /// <summary>
    /// The instance an edit belongs to, and where in its body: an element materialised for one, or an instance's
    /// own root, whose parts are its Prototype root's.
    /// </summary>
    private static (ElementId Instance, string Path)? Site(World world, Entity element) =>
        element.IsMaterialised ? (element.InstanceOf, element.BodyPath)
        : element.Components.Any(id => world.GetComponent(id)?.SchemaName == InstanceSchema.Name) ? (element.Id, string.Empty)
        : null;

    private static Result<Change[]> Field(World world, SetField set)
    {
        if (world.GetComponent(set.Holder) is { } component)
        {
            // The definition and the overrides are edited as they are.
            if (component.SchemaName is InstanceSchema.Name or OverrideSchema.Name)
            {
                return Pass(set);
            }

            if (world.GetEntity(component.Owner) is not { } owner || Site(world, owner) is not { } site)
            {
                return Pass(set);
            }

            if (component.Schema?.Field(set.FieldId) is not { } field)
            {
                return Refused(owner, "this build does not know the field, so it cannot be overridden");
            }

            return Pair(Upsert(world, site.Instance, site.Path, Override.Key(component.SchemaName, field.Name), set.Value), set);
        }

        // An instance's root keeps its own fields; an element materialised from a Prototype does not.
        if (world.GetEntity(set.Holder) is not { IsMaterialised: true } element)
        {
            return Pass(set);
        }

        switch (set.FieldId)
        {
            case EntitySchema.ParentField:
                return Move(world, set, element);
            case EntitySchema.ChildrenField:
            case EntitySchema.ComponentsField:
                return Refused(element, "change its order through overrides");
            case EntitySchema.BodyPathField:
            case EntitySchema.InstanceOfField:
                return Refused(element, "leave what says where it came from");
            case EntitySchema.ContextField:
            case EntitySchema.ContextClosedField:
                return Refused(element, "provide its context on the Prototype");
            default:
                var name = world.SchemaOf(element.Id)?.Field(set.FieldId)?.Name;
                return name is null
                    ? Refused(element, "this build does not know the field, so it cannot be overridden")
                    : Pair(Upsert(world, element.InstanceOf, element.BodyPath, name, set.Value), set);
        }
    }

    /// <summary>
    /// The override that sets one field on the element at a path: the one already there, grown, or a new one.
    /// The value travels in its tagged form, so the override needs no schema to be read.
    /// </summary>
    private static Change Upsert(World world, ElementId instance, string path, string key, Value value)
    {
        var tagged = new RawValue(value.ToJson());
        if (world.GetEntity(instance) is { } entity)
        {
            foreach (var id in entity.Components)
            {
                if (world.GetComponent(id) is not { SchemaName: OverrideSchema.Name } component)
                {
                    continue;
                }

                var existing = Override.Read(component);
                if (existing.Op != OverrideSchema.Set || existing.Path != path)
                {
                    continue;
                }

                var entries = existing.Fields.Entries.Where(pair => pair.Key != key).Append(new KeyValuePair<string, Value>(key, tagged));
                return new SetField(component.Id, OverrideSchema.FieldsField, new MapValue(entries));
            }
        }

        return Add(instance, Override.Setting(path, new MapValue([new(key, tagged)])));
    }

    private static Change Add(ElementId instance, Override edit) => new AddComponent(instance, OverrideSchema.Name, 1, edit.ToFields());

    private static Result<Change[]> Move(World world, SetField set, Entity element)
    {
        var parent = set.Value is RefValue { IsNone: false } to ? world.GetEntity(to.Target) : null;
        if (parent is null || Site(world, parent) is not { } site || site.Instance != element.InstanceOf)
        {
            return Refused(element, "move it only within its instance");
        }

        return Pair(Add(element.InstanceOf, Override.Moving(element.BodyPath, site.Path, -1)), set);
    }

    /// <summary>
    /// A removal inside an instance lands at once, and is kept as an override so the element stays gone when the
    /// Prototype changes. An element an add placed goes when that add is undone, with nothing more said.
    /// </summary>
    private static Result<Change[]> Removal(World world, RemoveEntity removal)
    {
        if (world.GetEntity(removal.Entity) is not { IsMaterialised: true } element)
        {
            return Pass(removal);
        }

        if (world.GetEntity(element.InstanceOf) is { } instance)
        {
            foreach (var id in instance.Components)
            {
                if (world.GetComponent(id) is { SchemaName: OverrideSchema.Name } component)
                {
                    var add = Override.Read(component);
                    if (add.Op == OverrideSchema.Add && Derivation.Of(instance.Id, add.Id) == element.Id)
                    {
                        return Pair(new RemoveComponent(component.Id), removal);
                    }
                }
            }
        }

        return Pair(Add(element.InstanceOf, Override.Removing(element.BodyPath)), removal);
    }

    private static Result<Change[]> Component(World world, RemoveComponent removal)
    {
        if (world.GetComponent(removal.Component) is not { } component || component.SchemaName is InstanceSchema.Name or OverrideSchema.Name)
        {
            return Pass(removal);
        }

        if (world.GetEntity(component.Owner) is { } owner && Site(world, owner) is not null)
        {
            return Refused(owner, owner.IsMaterialised ? "remove the whole element, or change the Prototype" : "its parts are its Prototype's: change the Prototype, or remove the instance");
        }

        return Pass(removal);
    }

    private static Result<Change[]> Addition(World world, ElementId parent, Change change, string advice)
    {
        return world.GetEntity(parent) is { } entity && Site(world, entity) is not null
            ? Refused(entity, advice)
            : Pass(change);
    }

    private static Result<Change[]> Other(World world, Change change)
    {
        var holder = change switch
        {
            SetItemAt item => item.Holder,
            AppendItem append => append.Holder,
            InsertItem insert => insert.Holder,
            RemoveItemAt removeAt => removeAt.Holder,
            SetKey setKey => setKey.Holder,
            RemoveKey removeKey => removeKey.Holder,
            ProvideContext provide => provide.Entity,
            DropContext drop => drop.Entity,
            _ => ElementId.Empty,
        };

        var element = world.GetEntity(holder) ?? (world.GetComponent(holder) is { } component ? world.GetEntity(component.Owner) : null);
        return element is { IsMaterialised: true }
            ? Refused(element, "write its whole field as an override; this build does not capture an item change here")
            : Pass(change);
    }

    private static Result<Change[]> Refused(Entity element, string advice) => Result<Change[]>.Fail(new HearthError(
            ErrorCode.ValidationFailed,
            element.IsMaterialised ? $"{element} comes from a Prototype: {advice}." : $"{element} is an instance: {advice}.",
            element.Id.ToShortString())
        .WithDetail("instance", (element.IsMaterialised ? element.InstanceOf : element.Id).ToShortString())
        .WithDetail("reason", "materialised"));
}
