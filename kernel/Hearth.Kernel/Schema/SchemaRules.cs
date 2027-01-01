using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>
/// The rules every schema obeys, independent of the registry: the meta-schema constraints and the
/// field-ID discipline. The registry adds the version-to-version rules when a schema is registered.
/// </summary>
public static class SchemaRules
{
    public static Result Validate(Schema schema)
    {
        if (schema.Major < 1)
        {
            return Fail(schema, "major", "A major version starts at 1.");
        }

        if (schema.Minor < 0)
        {
            return Fail(schema, "minor", "A minor version is not negative.");
        }

        var fieldIds = new HashSet<int>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in schema.Fields)
        {
            var path = $"fields[{field.Id}]";
            if (field.Id is < FieldDef.MinId or > FieldDef.MaxId)
            {
                return Fail(schema, path, $"Field id {field.Id} is outside 1 to {FieldDef.MaxId}.");
            }

            if (field.Id is >= FieldDef.KernelRangeStart and <= FieldDef.KernelRangeEnd)
            {
                return Fail(schema, path, $"Field id {field.Id} is in the kernel's range {FieldDef.KernelRangeStart} to {FieldDef.KernelRangeEnd}.");
            }

            if (!fieldIds.Add(field.Id))
            {
                return Fail(schema, path, $"Field id {field.Id} appears twice.");
            }

            if (schema.Reserved.Contains(field.Id))
            {
                return Fail(schema, path, $"Field id {field.Id} is reserved and cannot be used.");
            }

            if (!Schema.IdentifierPattern.IsMatch(field.Name))
            {
                return Fail(schema, path, $"Field name \"{field.Name}\" must be lowerCamelCase.");
            }

            if (!names.Add(field.Name))
            {
                return Fail(schema, path, $"Field name \"{field.Name}\" appears twice.");
            }

            if (field.Type.Kind == FieldKind.Raw)
            {
                return Fail(schema, path, "A declared field cannot have type raw.");
            }

            if (field.Relation is { } relation)
            {
                if (!field.Type.IsRelation)
                {
                    return Fail(schema, path, "A relation belongs on a ref, list(ref) or set(ref) field.");
                }

                if (relation.Cardinality == Cardinality.One && field.Type.Kind != FieldKind.Ref)
                {
                    return Fail(schema, path, "Cardinality one needs a ref field.");
                }

                if (relation.Cardinality == Cardinality.Many && field.Type.Kind != FieldKind.Set)
                {
                    return Fail(schema, path, "Cardinality many needs a set(ref) field.");
                }

                if (relation.Cardinality == Cardinality.Ordered && field.Type.Kind != FieldKind.List)
                {
                    return Fail(schema, path, "Cardinality ordered needs a list(ref) field.");
                }
            }
            else if (field.Type.IsRelation)
            {
                return Fail(schema, path, "A ref field declares a relation with kind, cardinality and onRemoved.");
            }

            if (field.MaxElements is { } && !field.Type.IsCollection)
            {
                return Fail(schema, path, "maxElements belongs on a collection field.");
            }

            if (field.Default is { } defaultValue)
            {
                var check = ValueChecks.Validate(field.Type, defaultValue, path);
                if (check.IsError)
                {
                    return Result.Fail(check.Error.At($"{path}/default"));
                }

                var budget = ValueChecks.WithinBudget(field, defaultValue, $"{path}/default");
                if (budget.IsError)
                {
                    return budget;
                }
            }
        }

        var reservedIds = new HashSet<int>();
        foreach (var id in schema.Reserved)
        {
            if (!reservedIds.Add(id))
            {
                return Fail(schema, "reserved", $"Reserved id {id} appears twice.");
            }
        }

        // Port ids are unique within their kind. Names are unique across both kinds, so a tool never
        // sees an action and an event that read the same.
        var eventIds = new HashSet<int>();
        var actionIds = new HashSet<int>();
        var portNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (port, kind, ids) in schema.Events.Select(p => (p, "events", eventIds)).Concat(schema.Actions.Select(p => (p, "actions", actionIds))))
        {
            var path = $"{kind}[{port.Id}]";
            if (port.Id < 1)
            {
                return Fail(schema, path, "A port id is positive.");
            }

            if (!ids.Add(port.Id))
            {
                return Fail(schema, path, $"Port id {port.Id} appears twice.");
            }

            if (!Schema.IdentifierPattern.IsMatch(port.Name))
            {
                return Fail(schema, path, $"Port name \"{port.Name}\" must be lowerCamelCase.");
            }

            if (!portNames.Add(port.Name))
            {
                return Fail(schema, path, $"Port name \"{port.Name}\" appears twice.");
            }

            foreach (var (parameter, typeText) in port.Params)
            {
                if (!FieldType.TryParse(typeText, out _, out var error))
                {
                    return Fail(schema, path, $"Parameter \"{parameter}\" has an unknown type: {error}");
                }
            }
        }

        foreach (var affordance in schema.Affordances)
        {
            if (!Schema.IdentifierPattern.IsMatch(affordance))
            {
                return Fail(schema, "affordances", $"Affordance \"{affordance}\" must be lowerCamelCase.");
            }
        }

        return Result.Ok();
    }

    /// <summary>
    /// The version rules within one major version. A newer minor keeps every older field's id, name and
    /// type, or lists the id as reserved. It never reuses a reserved id, and a minor that is already
    /// registered is immutable: the same number must mean the same schema.
    /// </summary>
    public static Result CheckEvolution(Schema older, Schema newer)
    {
        if (older.Name != newer.Name)
        {
            return Fail(newer, "name", "Evolution is checked within one schema name.");
        }

        if (older.Major != newer.Major)
        {
            return Fail(newer, "major", "A new major version is a new family and is not checked against the old one.");
        }

        if (newer.Minor <= older.Minor)
        {
            return Fail(newer, "minor", $"Minor {newer.Minor} does not come after {older.Minor}.");
        }

        var newerFields = newer.Fields.ToDictionary(static f => f.Id);
        foreach (var old in older.Fields)
        {
            if (newerFields.TryGetValue(old.Id, out var kept))
            {
                if (kept.Name != old.Name || kept.Type != old.Type)
                {
                    return Fail(newer, $"fields[{old.Id}]", $"Field {old.Id} changed from \"{old.Name}: {old.Type}\" to \"{kept.Name}: {kept.Type}\". Field ids keep their name and type forever; add a new field instead.");
                }
            }
            else if (!newer.IsReserved(old.Id))
            {
                return Fail(newer, "reserved", $"Field {old.Id} ({old.Name}) is gone but not reserved. Reserve it so the id is never reused.");
            }
        }

        foreach (var field in newer.Fields)
        {
            if (older.IsReserved(field.Id))
            {
                return Fail(newer, $"fields[{field.Id}]", $"Field id {field.Id} was reserved in v{older.Major}.{older.Minor} and cannot be reused.");
            }
        }

        return Result.Ok();
    }

    private static Result Fail(Schema schema, string? path, string message) =>
        Result.Fail(new HearthError(ErrorCode.SchemaViolation, message, path).WithDetail("schema", schema.Version.ToString()));
}
