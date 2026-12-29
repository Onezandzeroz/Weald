using System.Reflection;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;

namespace Hearth.Kernel.Schemas;

/// <summary>
/// Every schema this build knows, native and user-authored alike. Registers with the field-ID
/// discipline enforced, resolves the latest minor per major, and answers whether a schema is known
/// at all, which is what decides dormancy.
/// </summary>
public sealed class SchemaRegistry
{
    private readonly Dictionary<string, Dictionary<int, List<Schema>>> _byNameAndMajor = new(StringComparer.Ordinal);

    private readonly Dictionary<SchemaVersion, Schema> _byVersion = [];

    public IReadOnlyCollection<Schema> All => _byVersion.Values;

    public int Count => _byVersion.Count;

    /// <summary>Registers a schema after validating it and checking it against the latest known minor.</summary>
    public Result<Schema> Register(Schema schema)
    {
        var valid = SchemaRules.Validate(schema);
        if (valid.IsError)
        {
            return Result<Schema>.Fail(valid.Error!);
        }

        var version = schema.Version;
        if (_byVersion.TryGetValue(version, out var known))
        {
            return known.Fingerprint == schema.Fingerprint
                ? known
                : Result<Schema>.Fail(new HearthError(ErrorCode.SchemaViolation, $"Schema {version} is already registered with a different fingerprint. A published minor version is immutable.", null, null, new Dictionary<string, string> { ["registered"] = known.Fingerprint.ToString(), ["offered"] = schema.Fingerprint.ToString() }));
        }

        if (Latest(schema.Name, schema.Major) is { } latest && schema.Minor > latest.Minor)
        {
            var evolution = SchemaRules.CheckEvolution(latest, schema);
            if (evolution.IsError)
            {
                return Result<Schema>.Fail(evolution.Error!);
            }
        }

        if (!_byNameAndMajor.TryGetValue(schema.Name, out var majors))
        {
            majors = new Dictionary<int, List<Schema>>();
            _byNameAndMajor[schema.Name] = majors;
        }

        if (!majors.TryGetValue(schema.Major, out var minors))
        {
            minors = [];
            majors[schema.Major] = minors;
        }

        minors.Add(schema);
        minors.Sort(static (a, b) => a.Minor.CompareTo(b.Minor));
        _byVersion[version] = schema;
        return schema;
    }

    public Result<Schema> RegisterJson(string json) => SchemaJson.Parse(json).Bind(Register);

    /// <summary>The highest minor this build knows for a name and major, or null when the major is unknown.</summary>
    public Schema? Latest(string name, int major) =>
        _byNameAndMajor.TryGetValue(name, out var majors) && majors.TryGetValue(major, out var minors) ? minors[^1] : null;

    /// <summary>The exact version, or null when this build does not know it.</summary>
    public Schema? Exact(string name, int major, int minor) => _byVersion.GetValueOrDefault(new SchemaVersion(name, major, minor));

    public Schema? Exact(SchemaVersion version) => Exact(version.Name, version.Major, version.Minor);

    public bool Knows(string name, int major) => Latest(name, major) is not null;

    /// <summary>Every schema that satisfies an interface, latest minor per major.</summary>
    public IEnumerable<Schema> Implementing(string interfaceName) =>
        _byNameAndMajor.Values.SelectMany(static majors => majors.Values).Select(static minors => minors[^1]).Where(schema => schema.ImplementsInterface(interfaceName));

    /// <summary>
    /// Loads the native schemas this build ships, as JSON documents beside the kernel assembly.
    /// Native and user schemas take the same path: data in, validated, registered.
    /// </summary>
    public static Result<SchemaRegistry> CreateDefault()
    {
        var registry = new SchemaRegistry();
        var assembly = typeof(SchemaRegistry).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".json", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            var registered = registry.RegisterJson(reader.ReadToEnd());
            if (registered.IsError)
            {
                return Result<SchemaRegistry>.Fail(registered.Error.At(name));
            }
        }

        return registry;
    }
}
