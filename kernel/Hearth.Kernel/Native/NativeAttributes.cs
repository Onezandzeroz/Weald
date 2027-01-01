using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Native;

/// <summary>
/// Marks a class as the one definition of a native component's schema. Its fields, events and actions
/// are constants in the class, each carrying what the schema says of it. A source generator reads
/// the class as the kernel compiles and emits the schema as data beside it, so the schema the
/// registry holds, the ids the kernel reads by and the names it looks up cannot drift apart.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class NativeComponentAttribute(string name) : Attribute
{
    /// <summary>The schema's name, such as <c>core.mesh</c>.</summary>
    public string Name { get; } = name;

    /// <summary>The major version. A field id is never reused or removed within one.</summary>
    public int Major { get; init; } = 1;

    /// <summary>The description of minor version zero. <see cref="NativeVersionAttribute"/> gives a later one's.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>The interfaces the component implements, by name.</summary>
    public string[] Implements { get; init; } = [];

    /// <summary>What the thing is for, in a word a machine reads: <c>grasp</c>, <c>open</c>, <c>read</c>.</summary>
    public string[] Affordances { get; init; } = [];
}

/// <summary>
/// A minor version of a native component and its description. Fields carry the minor they arrived
/// in, and a minor's schema holds every field that had arrived by then: minors add and never take back.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class NativeVersionAttribute(int minor, string description) : Attribute
{
    public int Minor { get; } = minor;

    public string Description { get; } = description;
}

/// <summary>A field of a native component, on the constant that holds its id.</summary>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class NativeFieldAttribute(int id, string name, string type) : Attribute
{
    public int Id { get; } = id;

    public string Name { get; } = name;

    /// <summary>The field's type in the schema's canonical text: <c>vector</c>, <c>list(ref(entity))</c>, <c>asset(mesh)</c>.</summary>
    public string Type { get; } = type;

    /// <summary>The default in the schema's JSON: <c>[0, 0, 0]</c>, <c>"point"</c>, <c>true</c>. Absent is the type's zero.</summary>
    public string? Default { get; init; }

    public ReplicationPolicy Replication { get; init; }

    /// <summary>The unit the value is in, such as <c>metre</c>.</summary>
    public string? Unit { get; init; }

    /// <summary>What the field means, for editors and for agents.</summary>
    public string? Hint { get; init; }

    /// <summary>The minor version the field arrived in. Zero for the first.</summary>
    public int Since { get; init; }
}

/// <summary>The relation a reference field is: its kind, how many it holds, and what becomes of it when its target is removed.</summary>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class NativeRelationAttribute(RelationKind kind, Cardinality cardinality, OnTargetRemoved onRemoved) : Attribute
{
    public RelationKind Kind { get; } = kind;

    public Cardinality Cardinality { get; } = cardinality;

    public OnTargetRemoved OnRemoved { get; } = onRemoved;
}

/// <summary>An event the component emits, on the constant that holds its port id. Each parameter is <c>name: type</c>.</summary>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class NativeEventAttribute(int id, string name, params string[] parameters) : Attribute
{
    public int Id { get; } = id;

    public string Name { get; } = name;

    public string[] Parameters { get; } = parameters;
}

/// <summary>An action the component takes, on the constant that holds its port id. Each parameter is <c>name: type</c>.</summary>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class NativeActionAttribute(int id, string name, params string[] parameters) : Attribute
{
    public int Id { get; } = id;

    public string Name { get; } = name;

    public string[] Parameters { get; } = parameters;
}
