using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Embers;

/// <summary>
/// What an Ember may read outside itself, resolved against the entity it is attached to. A capitalised
/// name is a sibling component, by its schema's short name, or a direct child entity, by its name.
/// </summary>
public sealed class EmberSite
{
    public EmberSite(World world, ElementId entity)
    {
        World = world;
        Entity = entity;
    }

    public World World { get; }

    public ElementId Entity { get; }

    /// <summary>Where an outside member lives: the element that holds it, the field, and the field's type.</summary>
    public Result<(ElementId Holder, int FieldId, FieldType Type)> Locate(string type, string member)
    {
        var owner = World.GetEntity(Entity);
        if (owner is null)
        {
            return Result<(ElementId, int, FieldType)>.Fail(new HearthError(ErrorCode.NotFound, "The entity this Ember is attached to no longer exists.", $"{type}.{member}")
                .WithDetail("expected", "an entity").WithDetail("found", "none"));
        }

        var siblings = owner.Components.Select(id => World.GetComponent(id)).Where(c => c is not null && ShortName(c.SchemaName) == type).Select(static c => c!).ToArray();
        if (siblings.Length > 1)
        {
            return Ambiguous(type, "component", siblings.Select(static c => c.Id.ToShortString()).ToArray(), member);
        }

        if (siblings.Length == 1)
        {
            var schema = siblings[0].Schema;
            if (schema is null)
            {
                return Result<(ElementId, int, FieldType)>.Fail(new HearthError(ErrorCode.Dormant, $"The component {type} is dormant: this build does not know its schema, so nothing reads it yet.", $"{type}.{member}"));
            }

            var field = schema.Field(member);
            return field is null
                ? Result<(ElementId, int, FieldType)>.Fail(new HearthError(ErrorCode.ValidationFailed, $"The component {type} has no field \"{member}\".", $"{type}.{member}")
                    .WithDetail("expected", "a field of " + type).WithDetail("found", member))
                : (siblings[0].Id, field.Id, field.Type);
        }

        var children = owner.Children.Select(id => World.GetEntity(id)).Where(e => e is not null && e.Name == type).Select(static e => e!).ToArray();
        if (children.Length > 1)
        {
            return Ambiguous(type, "child entity", children.Select(static e => e.Id.ToShortString()).ToArray(), member);
        }

        if (children.Length == 1)
        {
            var field = World.Schemas.Latest(EntitySchema.Name, 1)?.Field(member);
            return field is null
                ? Result<(ElementId, int, FieldType)>.Fail(new HearthError(ErrorCode.ValidationFailed, $"An entity has no field \"{member}\".", $"{type}.{member}")
                    .WithDetail("expected", "a field of an entity").WithDetail("found", member))
                : (children[0].Id, field.Id, field.Type);
        }

        // Nothing matches yet. The read is dormant, not wrong: it comes alive when the target appears.
        return Result<(ElementId, int, FieldType)>.Fail(new HearthError(ErrorCode.Dormant, $"Nothing here is called {type}: no sibling component has that schema name and no child entity has that name.", $"{type}.{member}")
            .WithDetail("expected", $"a sibling component called {type}, or a child entity named {type}").WithDetail("found", "nothing"));
    }

    /// <summary>
    /// The event `type.member` of a sibling component: the component, the port's number among the
    /// schema's events, and the types its parameters carry.
    /// </summary>
    public Result<(ElementId Component, int Port, FieldType[] Parameters)> Event(string type, string member)
    {
        var owner = World.GetEntity(Entity);
        if (owner is null)
        {
            return Result<(ElementId, int, FieldType[])>.Fail(new HearthError(ErrorCode.NotFound, "The entity this Ember is attached to no longer exists.", $"{type}.{member}")
                .WithDetail("expected", "an entity").WithDetail("found", "none"));
        }

        var siblings = owner.Components.Select(id => World.GetComponent(id)).Where(c => c is not null && ShortName(c.SchemaName) == type).Select(static c => c!).ToArray();
        if (siblings.Length > 1)
        {
            return Result<(ElementId, int, FieldType[])>.Fail(new HearthError(ErrorCode.Conflict, $"{siblings.Length} components here are called {type}: {string.Join(", ", siblings.Select(static c => c.Id.ToShortString()))}. Rename all but one.", $"{type}.{member}")
                .WithDetail("candidates", string.Join(";", siblings.Select(static c => c.Id.ToShortString()))));
        }

        if (siblings.Length == 0)
        {
            return Result<(ElementId, int, FieldType[])>.Fail(new HearthError(ErrorCode.Dormant, $"Nothing here is called {type}: no sibling component has that schema name. The handler waits for it.", $"{type}.{member}")
                .WithDetail("expected", $"a sibling component called {type}").WithDetail("found", "nothing"));
        }

        var schema = siblings[0].Schema;
        if (schema is null)
        {
            return Result<(ElementId, int, FieldType[])>.Fail(new HearthError(ErrorCode.Dormant, $"The component {type} is dormant: this build does not know its schema, so nothing reads its events yet.", $"{type}.{member}"));
        }

        var number = schema.Events.ToList().FindIndex(e => e.Name == member);
        if (number < 0)
        {
            return Result<(ElementId, int, FieldType[])>.Fail(new HearthError(ErrorCode.ValidationFailed, $"The component {type} has no event \"{member}\".", $"{type}.{member}")
                .WithDetail("expected", "an event of " + type).WithDetail("found", member));
        }

        var port = schema.Events[number];

        var parameters = new List<FieldType>();
        foreach (var (_, text) in port.Params)
        {
            if (!TypeCatalog.TryParse(text, out var parameter))
            {
                return Result<(ElementId, int, FieldType[])>.Fail(new HearthError(ErrorCode.ValidationFailed, $"The event {type}.{member} carries a parameter of \"{text}\", which is not a type of the catalogue.", $"{type}.{member}")
                    .WithDetail("expected", "a type of the catalogue").WithDetail("found", text));
            }

            parameters.Add(parameter);
        }

        return (siblings[0].Id, number, parameters.ToArray());
    }

    /// <summary>The type of `type.member`, for the checker.</summary>
    public Result<FieldType> Resolve(string type, string member)
    {
        var located = Locate(type, member);
        return located.IsError ? Result<FieldType>.Fail(located.Error!) : Result<FieldType>.Ok(located.Value.Type);
    }

    private static Result<(ElementId, int, FieldType)> Ambiguous(string type, string what, string[] ids, string member) =>
        Result<(ElementId, int, FieldType)>.Fail(new HearthError(ErrorCode.Conflict, $"{ids.Length} {what}s here are called {type}: {string.Join(", ", ids)}. Rename all but one.", $"{type}.{member}")
            .WithDetail("candidates", string.Join(";", ids)));

    /// <summary>The last segment of a schema name: `Knock` for `hearth.knocking.Knock`.</summary>
    public static string ShortName(string schemaName)
    {
        var dot = schemaName.LastIndexOf('.');
        return dot < 0 ? schemaName : schemaName[(dot + 1)..];
    }
}
