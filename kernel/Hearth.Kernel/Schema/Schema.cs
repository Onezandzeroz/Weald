using System.Text.RegularExpressions;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>
/// A component type as data: fields with stable ids, events, actions, the capabilities it needs,
/// the interfaces it satisfies and the affordances it offers. Native components and user-authored
/// ones share this one shape, so replication, persistence, Threshold and the inspector read the same schema.
/// </summary>
public sealed record Schema
{
    public static readonly Regex NamePattern = new(@"^[a-z][a-z0-9]*(\.[a-zA-Z][a-zA-Z0-9]*)+$", RegexOptions.Compiled);

    public static readonly Regex IdentifierPattern = new(@"^[a-z][a-zA-Z0-9]*$", RegexOptions.Compiled);

    private ContentHash? _fingerprint;

    private Dictionary<int, FieldDef>? _fieldsById;

    private Dictionary<string, FieldDef>? _fieldsByName;

    public required string Name { get; init; }

    public required int Major { get; init; }

    public required int Minor { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<FieldDef> Fields { get; init; } = [];

    public IReadOnlyList<int> Reserved { get; init; } = [];

    public IReadOnlyList<PortDef> Events { get; init; } = [];

    public IReadOnlyList<PortDef> Actions { get; init; } = [];

    public IReadOnlyList<string> Needs { get; init; } = [];

    public IReadOnlyList<string> Implements { get; init; } = [];

    public IReadOnlyList<string> Affordances { get; init; } = [];

    public SchemaVersion Version => new(Name, Major, Minor);

    /// <summary>SHA-256 of the canonical schema document. Two builds agree on a schema when their fingerprints agree.</summary>
    public ContentHash Fingerprint
    {
        get
        {
            _fingerprint ??= ContentHash.Of(SchemaJson.SerializeToUtf8(this));
            return _fingerprint.Value;
        }
    }

    public FieldDef? Field(int id) => (_fieldsById ??= Fields.ToDictionary(f => f.Id)).GetValueOrDefault(id);

    public FieldDef? Field(string name) => (_fieldsByName ??= Fields.ToDictionary(f => f.Name, StringComparer.Ordinal)).GetValueOrDefault(name);

    public bool IsReserved(int id) => Reserved.Contains(id);

    public bool ImplementsInterface(string interfaceName) => Implements.Contains(interfaceName, StringComparer.Ordinal);

    public override string ToString() => $"{Name} v{Major}.{Minor} ({Fields.Count} fields)";
}

/// <summary>Names a schema version exactly.</summary>
public readonly record struct SchemaVersion(string Name, int Major, int Minor)
{
    public override string ToString() => $"{Name} v{Major}.{Minor}";
}
