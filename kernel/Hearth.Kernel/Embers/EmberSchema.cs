using System.Text;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kindling;

namespace Hearth.Kernel.Embers;

/// <summary>
/// The component schema an Ember compiles to. Each param, input, output and state is a field carrying
/// its policy, and each event is a port. Field and port ids come from a stable hash of the schema's
/// name and the declaration's, so reordering declarations moves no id and a saved component still reads.
/// </summary>
public static class EmberSchema
{
    public const int Major = 1;

    public static Schema Build(Ember ember, IReadOnlyDictionary<string, FieldType> types, IReadOnlyDictionary<string, Value> constants, int statusFieldId)
    {
        var ids = StableIds(ember, ember.Params.Concat(ember.Inputs).Concat(ember.Outputs).Concat(ember.States).Select(static d => d.Name).Append(EmberCompiler.StatusName), ember.Events.Select(static e => e.Name));
        var hints = ember.Comments.Where(static c => c.Declaration is not null).GroupBy(static c => c.Declaration!, StringComparer.Ordinal)
            .ToDictionary(static g => g.Key, static g => string.Join(" ", g.Select(static c => c.Comment.Text.TrimStart('/', ' '))), StringComparer.Ordinal);

        var fields = ember.Params.Concat(ember.Inputs).Concat(ember.Outputs).Concat(ember.States).Select(decl =>
        {
            var type = types[decl.Name];
            return new FieldDef
            {
                Id = ids["field:" + decl.Name],
                Name = decl.Name,
                Type = type,
                Default = constants.TryGetValue(decl.Name, out var constant) ? constant : TypeCatalog.Zero(type),
                Replication = Policy(decl),
                Hint = hints.TryGetValue(decl.Name, out var hint) ? hint : null,
                Relation = type.Kind == FieldKind.Ref ? new RelationDecl(RelationKind.Link, Cardinality.One, OnTargetRemoved.Clear) : null,
                MaxElements = TypeCatalog.BudgetOf(type, decl.Budget)?.MaxElements,
                MaxBytes = TypeCatalog.BudgetOf(type, decl.Budget)?.MaxBytes,
            };
        }).Append(new FieldDef
        {
            Id = statusFieldId,
            Name = EmberCompiler.StatusName,
            Type = FieldType.String,
            Default = new StringValue(string.Empty),
            Replication = ReplicationPolicy.None,
            Hint = "The Ember's status. An unhandled error lands on it.",
        }).ToArray();

        var events = ember.Events.Select(decl => new PortDef
        {
            Id = ids["event:" + decl.Name],
            Name = decl.Name,
            Params = decl.Params.Select(p => ParseParam(p).Value).ToDictionary(static p => p.Name, static p => p.Type.ToCanonicalString(), StringComparer.Ordinal),
        }).ToArray();

        return new Schema
        {
            Name = ember.SchemaName,
            Major = Major,
            Minor = 0,
            Description = $"The Ember {ember.Name} of the pack {ember.Pack}, compiled from Kindling.",
            Fields = fields,
            Events = events,
            Needs = ember.Needs,
            Implements = ember.Implements,
        };
    }

    /// <summary>The replication policy a declaration carries: a param is set per instance, an output stays local, a state follows its sync class.</summary>
    public static ReplicationPolicy Policy(ValueDecl decl) => decl.Kind switch
    {
        PortKind.Param => ReplicationPolicy.Lww,
        PortKind.Input => ReplicationPolicy.None,
        PortKind.Output => ReplicationPolicy.None,
        _ => (decl.Sync ?? SyncClass.Local) switch
        {
            SyncClass.Owner => ReplicationPolicy.Lww,
            SyncClass.Keeper => ReplicationPolicy.Keeper,
            SyncClass.Stream => ReplicationPolicy.Stream,
            _ => ReplicationPolicy.None,
        },
    };

    /// <summary>An event parameter as the declaration writes it: `who: Resident`.</summary>
    public static Result<(string Name, FieldType Type)> ParseParam(string text)
    {
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var name = (colon < 0 ? text : text[..colon]).Trim();
        var typeName = (colon < 0 ? string.Empty : text[(colon + 1)..]).Trim();
        if (name.Length == 0 || !TypeCatalog.TryParse(typeName, out var type))
        {
            return new HearthError(ErrorCode.ValidationFailed, $"An event parameter is `name: Type`, and \"{text}\" is not.", null, null)
                .WithDetail("found", text).WithDetail("expected", "name: Type");
        }

        return (name, type);
    }

    /// <summary>
    /// Field and port ids for a schema. Each is one plus a stable hash of the schema's name and the
    /// key below half the schema's ceiling, kept clear of the kernel's range; two that meet are resolved in key order, which gives the
    /// same answer on every build.
    /// </summary>
    public static IReadOnlyDictionary<string, int> StableIds(Ember ember, IEnumerable<string> fields, IEnumerable<string> events)
    {
        var keys = fields.Select(static f => "field:" + f).Concat(events.Select(static e => "event:" + e)).OrderBy(static k => k, StringComparer.Ordinal);
        var taken = new HashSet<int>();
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            var id = 1 + (int)(Fnv1a(ember.SchemaName + "/" + key) % 500_000_000u);
            while (InKernelRange(id) || taken.Contains(id))
            {
                id++;
                if (id > FieldDef.MaxId)
                {
                    id = 1;
                }
            }

            taken.Add(id);
            ids[key] = id;
        }

        return ids;
    }

    private static bool InKernelRange(int id) => id is >= FieldDef.KernelRangeStart and <= FieldDef.KernelRangeEnd;

    private static uint Fnv1a(string text)
    {
        var hash = 2166136261u;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            hash ^= b;
            hash *= 16777619u;
        }

        return hash;
    }
}
