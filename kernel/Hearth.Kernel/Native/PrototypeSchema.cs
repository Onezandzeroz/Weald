using Hearth.Kernel.Native;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.prototype: a reusable thing whose body is the entity subtree under it.</summary>
[NativeComponent(PrototypeSchema.Name, Description = "Marks an entity as a Prototype: a reusable thing whose body is the entity subtree under it. An instance of it is an entity carrying core.instance, whose own children are a body materialised from this one.")]
[NativeVersion(1, "…and, for each group of variants the Prototype offers, the variant an instance takes when it chooses none.")]
public static partial class PrototypeSchema
{
    public const string Name = "core.prototype";

    [NativeField(ParametersField, "parameters", "map(string, raw)", Default = "{}", Hint = "The settings an instance may override, each with its tagged default.")]
    public const int ParametersField = 1;

    [NativeField(SocketsField, "sockets", "map(string, string)", Default = "{}", Hint = "Named places in the body, by path, where an instance may add content.")]
    public const int SocketsField = 2;

    [NativeField(AffordancesField, "affordances", "list(string)", Default = "[]", Hint = "What the thing is for, in words a machine reads: grasp, sit, open, read.")]
    public const int AffordancesField = 3;

    /// <summary>For each variant group, the variant an instance takes when it chooses none. Since v1.1.</summary>
    [NativeField(DefaultsField, "defaults", "map(string, string)", Default = "{}", Since = 1, Replication = ReplicationPolicy.Lww, Hint = "For each group of variants the Prototype offers, the one an instance takes when it chooses none, by the variant's name.")]
    public const int DefaultsField = 4;
}
