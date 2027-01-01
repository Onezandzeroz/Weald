using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;

namespace Hearth.Kernel.Tests;

public class SchemaTests
{
    private static SchemaRegistry Fresh() => SchemaRegistry.CreateDefault().Value;

    private static Schema Parse(string json) => SchemaJson.Parse(json).Value;

    [Fact]
    public void Native_schemas_load_as_data()
    {
        var registry = Fresh();

        Assert.Equal(14, registry.Count);
        Assert.True(registry.Knows("core.entity", 1));
        Assert.Equal(9, registry.Exact("core.entity", 1, 0)!.Fields.Count);
        Assert.Equal(11, registry.Exact("core.entity", 1, 1)!.Fields.Count);
        Assert.Equal(13, registry.Latest("core.entity", 1)!.Fields.Count);
        Assert.Equal(2, registry.Latest("core.entity", 1)!.Minor);
        Assert.Equal("position", registry.Latest("core.entity", 1)!.Field(6)!.Name);
        Assert.Equal(EntitySchema.PositionField, registry.Latest("core.entity", 1)!.Field("position")!.Id);
        Assert.Equal(EntitySchema.InstanceOfField, registry.Latest("core.entity", 1)!.Field("instanceOf")!.Id);
        Assert.Null(registry.Exact("core.entity", 1, 1)!.Field(EntitySchema.InstanceOfField));
        Assert.Equal(3, registry.Exact("core.prototype", 1, 0)!.Fields.Count);
        Assert.Equal(PrototypeSchema.DefaultsField, registry.Latest("core.prototype", 1)!.Field("defaults")!.Id);
        Assert.Equal(InstanceSchema.ChoicesField, registry.Latest("core.instance", 1)!.Field("choices")!.Id);
        Assert.Equal("group", registry.Latest(VariantSchema.Name, 1)!.Field(VariantSchema.GroupField)!.Name);
        Assert.Single(registry.Implementing("core.IToggle"));
        Assert.Contains("grasp", registry.Latest("core.grabbable", 1)!.Affordances);
    }

    [Fact]
    public void Schema_documents_round_trip_canonically()
    {
        var registry = Fresh();
        foreach (var schema in registry.All)
        {
            var text = SchemaJson.Serialize(schema);
            var again = SchemaJson.Serialize(Parse(text));

            Assert.Equal(text, again);
            Assert.Equal(schema.Fingerprint, Parse(text).Fingerprint);
        }
    }

    [Fact]
    public void Reader_accepts_any_key_order_and_writer_sorts_fields()
    {
        var shuffled = """
            {"minor":1,"major":1,"name":"test.thing","fields":[{"type":"int","name":"b","id":9},{"id":1,"name":"a","type":"int"}]}
            """;

        var schema = Parse(shuffled);

        Assert.Equal([1, 9], schema.Fields.Select(f => f.Id));
        Assert.Equal(1, schema.Minor);
    }

    [Fact]
    public void A_minor_version_behind_preserves_its_position()
    {
        var registry = Fresh();
        var v0 = Parse("""{"name":"test.mug","major":1,"minor":0,"fields":[{"id":1,"name":"capacity","type":"float"}]}""");
        var v2 = Parse("""{"name":"test.mug","major":1,"minor":2,"fields":[{"id":1,"name":"capacity","type":"float"},{"id":2,"name":"tint","type":"color"}]}""");

        Assert.True(registry.Register(v0).IsOk);
        Assert.True(registry.Register(v2).IsOk, "minor versions need not arrive in order");
        Assert.Equal(2, registry.Latest("test.mug", 1)!.Minor);
        Assert.Null(registry.Exact("test.mug", 1, 1));
        Assert.NotNull(registry.Exact("test.mug", 1, 0));
    }

    [Fact]
    public void Denials_carry_the_schema_version_and_a_path()
    {
        var result = SchemaJson.Parse("""{"name":"test.bad","major":1,"minor":0,"fields":[{"id":1,"name":"a","type":"int"},{"id":1,"name":"b","type":"int"}]}""");

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.SchemaViolation, result.Error.Code);
        Assert.Equal("fields[1]", result.Error.Path);
        Assert.Equal("test.bad v1.0", result.Error["schema"]);
        Assert.Contains("appears twice", result.Error.Message);
    }

    [Fact]
    public void Vectors_under_specs_agree_with_the_kernel()
    {
        var directory = TestRepo.SpecPath("entity-schema", "vectors");
        var files = Directory.GetFiles(directory, "*.json");
        Assert.NotEmpty(files);

        var failures = new List<string>();
        foreach (var file in files)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var root = document.RootElement;
            var registry = Fresh();
            Result<Schema> last = Result<Schema>.Fail(new HearthError(ErrorCode.NotImplementedYet, "no schema registered"));
            foreach (var schemaElement in root.GetProperty("register").EnumerateArray())
            {
                last = SchemaJson.Read(schemaElement).Bind(registry.Register);
            }

            var expect = root.GetProperty("expect");
            if (expect.ValueKind == JsonValueKind.String)
            {
                if (last.IsError)
                {
                    failures.Add($"{Path.GetFileName(file)}: expected ok, got {last.Error}");
                }

                continue;
            }

            var code = Enum.Parse<ErrorCode>(expect.GetProperty("code").GetString()!);
            var path = expect.TryGetProperty("path", out var pathElement) && pathElement.ValueKind == JsonValueKind.String ? pathElement.GetString() : null;
            var contains = expect.GetProperty("contains").GetString()!;
            if (last.IsOk)
            {
                failures.Add($"{Path.GetFileName(file)}: expected {code}, but registration succeeded");
            }
            else if (last.Error.Code != code || (path is not null && last.Error.Path != path) || !last.Error.Message.Contains(contains, StringComparison.Ordinal))
            {
                failures.Add($"{Path.GetFileName(file)}: expected {code} at '{path}' containing '{contains}', got {last.Error}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(files.Length >= 17, $"only {files.Length} vectors found");
    }
}
