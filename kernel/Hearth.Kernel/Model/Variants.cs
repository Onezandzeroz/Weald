using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// The variants a Prototype offers and the ones an instance takes. A variant is an entity under the Prototype's
/// root carrying <c>core.variant</c>, with <c>core.override</c> components of its own; the ones an instance takes
/// are laid over its body before the instance's own overrides.
/// </summary>
public static class Variants
{
    /// <summary>A record of one variant the instance takes: its name and its opinions, in the order they apply.</summary>
    public sealed record Taken(string Group, string Name, Override[] Opinions);

    /// <summary>The variant entities under a Prototype's root.</summary>
    public static IReadOnlyList<Entity> Offered(World world, ElementId prototype) =>
        world.GetEntity(prototype) is { } entity
            ? [.. world.Children(entity).Where(variant => Prototypes.IsVariant(world, variant.Id))]
            : [];

    /// <summary>The group and name a variant entity declares.</summary>
    public static (string Group, string Name)? Of(World world, ElementId variant)
    {
        foreach (var id in world.GetEntity(variant)?.Components ?? [])
        {
            if (world.GetComponent(id) is { SchemaName: VariantSchema.Name } component)
            {
                return (component.Get<StringValue>(VariantSchema.GroupField)?.Item ?? string.Empty, component.Get<StringValue>(VariantSchema.NameField)?.Item ?? string.Empty);
            }
        }

        return null;
    }

    /// <summary>For each group, the variant an instance takes when it chooses none.</summary>
    public static IReadOnlyDictionary<string, string> Defaults(World world, ElementId prototype)
    {
        foreach (var id in world.GetEntity(prototype)?.Components ?? [])
        {
            if (world.GetComponent(id) is { SchemaName: PrototypeSchema.Name } component)
            {
                return Names(component.Get<MapValue>(PrototypeSchema.DefaultsField));
            }
        }

        return new Dictionary<string, string>();
    }

    /// <summary>For each group, the variant an instance chooses.</summary>
    public static IReadOnlyDictionary<string, string> Chosen(World world, ElementId instance)
    {
        foreach (var id in world.GetEntity(instance)?.Components ?? [])
        {
            if (world.GetComponent(id) is { SchemaName: InstanceSchema.Name } component)
            {
                return Names(component.Get<MapValue>(InstanceSchema.ChoicesField));
            }
        }

        return new Dictionary<string, string>();
    }

    /// <summary>
    /// The variants an instance takes, by group in ordinal order: the one it chooses where the Prototype offers
    /// it, else the Prototype's default where there is one, else none.
    /// </summary>
    public static IReadOnlyList<Taken> Take(World world, ElementId prototype, Component definition)
    {
        var chosen = Names(definition.Get<MapValue>(InstanceSchema.ChoicesField));
        var defaults = Defaults(world, prototype);
        var offered = new Dictionary<string, List<(Entity Entity, string Name)>>(StringComparer.Ordinal);
        foreach (var variant in Offered(world, prototype))
        {
            if (Of(world, variant.Id) is not { } declared)
            {
                continue;
            }

            if (!offered.TryGetValue(declared.Group, out var group))
            {
                group = [];
                offered[declared.Group] = group;
            }

            group.Add((variant, declared.Name));
        }

        var taken = new List<Taken>();
        foreach (var group in offered.Keys.Concat(chosen.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            if (!offered.TryGetValue(group, out var variants))
            {
                continue;
            }

            var named = chosen.TryGetValue(group, out var choice) && variants.Any(variant => variant.Name == choice)
                ? choice
                : defaults.TryGetValue(group, out var fallback) && variants.Any(variant => variant.Name == fallback) ? fallback : null;
            var the = variants.FirstOrDefault(variant => variant.Name == named);
            if (the.Entity is null)
            {
                continue;
            }

            var opinions = the.Entity.Components.Select(id => world.GetComponent(id)).OfType<Component>()
                .Where(component => component.SchemaName == OverrideSchema.Name).Select(Override.Read).ToArray();
            taken.Add(new Taken(group, the.Name, opinions));
        }

        return taken;
    }

    private static IReadOnlyDictionary<string, string> Names(MapValue? map) =>
        map?.Entries.Where(static pair => pair.Value is StringValue).ToDictionary(static pair => pair.Key, static pair => ((StringValue)pair.Value).Item, StringComparer.Ordinal)
        ?? new Dictionary<string, string>(StringComparer.Ordinal);
}
