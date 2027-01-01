using System.Reflection;
using Hearth.Kernel.Native;
using Hearth.Kernel.Schemas;

namespace Hearth.Kernel.Tests;

/// <summary>
/// A native component is defined once, in C#. The generator emits its schema as the kernel compiles.
/// These hold the emitted text to the files under <c>specs/entity-schema/native</c>, which the
/// native fingerprints were recorded from, and the generated names to the ids the kernel reads by.
/// </summary>
public class NativeSchemaTests
{
    private static string GoldenDirectory => TestRepo.SpecPath("entity-schema", "native");

    private static string FileName(NativeSchemaFile schema) => $"{schema.Name}.v{schema.Major}.{schema.Minor}.json";

    [Fact]
    public void Generated_schemas_are_their_golden_files_byte_for_byte()
    {
        Assert.Equal(14, NativeSchemas.All.Count);

        foreach (var schema in NativeSchemas.All)
        {
            var path = Path.Combine(GoldenDirectory, FileName(schema));
            Assert.True(File.Exists(path), $"No golden file for {schema.Name} {schema.Major}.{schema.Minor}.");
            Assert.Equal(File.ReadAllText(path), schema.Json);
        }

        // A golden file with no definition behind it is a stale one.
        var goldens = Directory.GetFiles(GoldenDirectory, "*.json").Select(Path.GetFileName).Order(StringComparer.Ordinal);
        Assert.Equal(NativeSchemas.All.Select(FileName).Order(StringComparer.Ordinal), goldens);
    }

    [Fact]
    public void The_default_registry_is_exactly_the_generated_schemas()
    {
        var registry = SchemaRegistry.CreateDefault().Value;

        Assert.Equal(
            NativeSchemas.All.Select(static s => (s.Name, s.Major, s.Minor)).Order(),
            registry.All.Select(static s => (s.Name, s.Major, s.Minor)).Order());
    }

    [Theory]
    [InlineData("core.entity", 0, "aa370ff0a5c74c969c2ce78db4b45ae3a22575eefbff88344076eebbfb02ca53")]
    [InlineData("core.entity", 1, "7a574e8054a60416956d3fbf86fb844c6ce115c33e086716f647fb424424aabd")]
    [InlineData("core.entity", 2, "1d080a94b0c58172074896cc0e950a74464b7c8da4ae01b1fcc22e6f7a5077da")]
    [InlineData("core.mesh", 0, "71a7a8b46a5fa91191c11889e91b376b57b07444f295c27e15945b0f7673ea66")]
    [InlineData("core.light", 0, "f91203a3824bd72b1cb3420c7d5f020d6eac6eb4e49f19988003c952ffb56bf6")]
    [InlineData("core.audioSource", 0, "2f0087219e751d4720177f0b0fe944b8c98723b8964e25905ff7f0fb56f8bec9")]
    [InlineData("core.grabbable", 0, "9a6fed436ec1c2230e7a718112a108bc527841db92071fb9e1e900926215fa52")]
    [InlineData("core.toggle", 0, "e435514d155109bbe5d149574360439a8de045030bd72556bb216c0293d1a10a")]
    [InlineData("core.prototype", 0, "2565026905aaf7198fea514d053eac05b92e2e2846f8f1d720a58e8cb0432864")]
    [InlineData("core.prototype", 1, "74b1409982edf3795ca45223688a0fc42bb1d91867c597142b74f17f9579b370")]
    [InlineData("core.instance", 0, "328e70ad94093450ff77720ef68034bcb8b8a57ca62fd871e33d7d5066b61874")]
    [InlineData("core.instance", 1, "b3f4c1d77a5f3cb73821ce9170bab077e44a55a664b7b0515f90a143e70d121b")]
    [InlineData("core.variant", 0, "4c05b86e671686c0c0b59bd07aa0bd470cf5f7de2a4c7e98b1a4c1bdb833835f")]
    [InlineData("core.override", 0, "6dfd4f82fc439942b9c5f35c3336a3015544ea09feb24d13ffa63c4bb8af9f67")]
    public void Native_fingerprints_are_as_recorded(string name, int minor, string fingerprint)
    {
        var schema = SchemaRegistry.CreateDefault().Value.Exact(name, 1, minor)!;

        Assert.Equal(fingerprint, schema.Fingerprint.ToString());
    }

    [Fact]
    public void Every_field_of_a_definition_is_the_field_its_schema_holds()
    {
        var registry = SchemaRegistry.CreateDefault().Value;
        var definitions = typeof(NativeSchemaFile).Assembly.GetTypes().Where(static t => t.GetCustomAttribute<NativeComponentAttribute>() is not null).ToArray();

        Assert.Equal(10, definitions.Length);

        foreach (var definition in definitions)
        {
            var component = definition.GetCustomAttribute<NativeComponentAttribute>()!;
            var schema = registry.Latest(component.Name, component.Major)!;
            var fields = definition.GetFields(BindingFlags.Public | BindingFlags.Static).Where(static f => f.Name.EndsWith("Field", StringComparison.Ordinal)).ToArray();
            foreach (var field in fields)
            {
                var id = (int)field.GetRawConstantValue()!;
                var name = (string)definition.GetField(field.Name[..^"Field".Length] + "Name", BindingFlags.Public | BindingFlags.Static)!.GetRawConstantValue()!;

                Assert.Equal(name, schema.Field(id)!.Name);
                Assert.Equal(id, schema.Field(name)!.Id);
            }

            Assert.Equal(fields.Length, schema.Fields.Count);
        }
    }
}
