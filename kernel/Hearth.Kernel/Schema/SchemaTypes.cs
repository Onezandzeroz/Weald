using System.Text.RegularExpressions;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>
/// How a field travels between participants. <see cref="None"/> is the default: the value lives on
/// each client and never leaves it. The reliable content channel carries <see cref="Lww"/> (last
/// writer wins per field version), <see cref="Keeper"/> (the Keeper decides after validation),
/// <see cref="Append"/> and <see cref="Sequence"/>. <see cref="Stream"/> is the lossy channel for
/// poses and continuous drives: latest wins, interpolated on arrival.
/// </summary>
public enum ReplicationPolicy
{
    None,
    Lww,
    Keeper,
    Append,
    Sequence,
    Stream,
}

/// <summary>
/// One field of a schema. The id is permanent within the major version: fields are added, never
/// reused, and reserved on removal. The wire, the saved form and the content hash address fields by id.
/// </summary>
public sealed record FieldDef
{
    public const int MinId = 1;

    public const int MaxId = 536_870_911;

    /// <summary>The kernel keeps this range for built-in use, as protobuf does for its own.</summary>
    public const int KernelRangeStart = 19_000;

    public const int KernelRangeEnd = 19_999;

    public required int Id { get; init; }

    public required string Name { get; init; }

    public required FieldType Type { get; init; }

    public Value? Default { get; init; }

    public ReplicationPolicy Replication { get; init; }

    public string? Unit { get; init; }

    public string? Hint { get; init; }

    /// <summary>Present only on relation fields, where it declares kind, cardinality and lifecycle.</summary>
    public RelationDecl? Relation { get; init; }

    /// <summary>The most items a collection field may hold. Null is no budget.</summary>
    public int? MaxElements { get; init; }

    /// <summary>The most bytes the field's value may take, in the kernel's count. Null is no budget.</summary>
    public long? MaxBytes { get; init; }

    public bool IsRelation => Type.IsRelation;

    public override string ToString() => $"{Id} {Name}: {Type.ToCanonicalString()}";
}

/// <summary>An event or an action a component exposes. Port ids are stable within the major version like field ids.</summary>
public sealed record PortDef
{
    public required int Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Parameter names with their canonical type text.</summary>
    public IReadOnlyDictionary<string, string> Params { get; init; } = new Dictionary<string, string>();

    public override string ToString() => $"{Name}({string.Join(", ", Params.Select(pair => $"{pair.Key}: {pair.Value}"))})";
}

/// <summary>
/// The built-in schema of every entity. An entity's own fields are a component like any other, so
/// validation, version tolerance and unknown-field preservation apply to the tree itself.
/// </summary>
public static class EntitySchema
{
    public const string Name = "core.entity";

    public const int ParentField = 1;

    public const int ChildrenField = 2;

    public const int ComponentsField = 3;

    public const int NameField = 4;

    public const int ActiveField = 5;

    public const int PositionField = 6;

    public const int RotationField = 7;

    public const int ScaleField = 8;

    public const int TagsField = 9;

    /// <summary>The context values an entity provides to what hangs under it, by dotted name, each in its tagged form. Since v1.1.</summary>
    public const int ContextField = 10;

    /// <summary>True when what hangs under the entity inherits no context from above it. Since v1.1.</summary>
    public const int ContextClosedField = 11;

    /// <summary>A context name: dotted lowerCamel segments, such as <c>outfit.accent</c> or <c>world.rules.maxSpeed</c>.</summary>
    public static readonly Regex ContextNamePattern = new(@"^[a-z][A-Za-z0-9_]*(\.[a-z][A-Za-z0-9_]*)*$", RegexOptions.Compiled);

    public static readonly Regex EntityNamePattern = new(@"^[a-z][a-zA-Z0-9]*$|^[A-Z][a-zA-Z0-9]*( [A-Z][a-zA-Z0-9]*)*$", RegexOptions.Compiled);

    public static VectorValue DefaultPosition { get; } = new(0, 0, 0);

    public static QuaternionValue DefaultRotation { get; } = QuaternionValue.Identity;

    public static VectorValue DefaultScale { get; } = new(1, 1, 1);
}
