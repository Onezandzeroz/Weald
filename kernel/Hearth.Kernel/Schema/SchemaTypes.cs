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
