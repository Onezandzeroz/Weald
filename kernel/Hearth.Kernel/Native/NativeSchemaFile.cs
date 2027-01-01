namespace Hearth.Kernel.Native;

/// <summary>
/// One native schema as the generator emitted it from its definition: the schema's name and
/// version, and its JSON in the form the schema files under <c>specs/entity-schema/native</c>
/// are kept in, which a test holds it to byte for byte.
/// </summary>
public sealed record NativeSchemaFile(string Name, int Major, int Minor, string Json);
