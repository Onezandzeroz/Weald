using System.Text;
using System.Text.Json;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;
using Hearth.Kindling;

namespace Hearth.Host;

/// <summary>
/// The `hearth kindling` commands: check, print, test and schema-pack. Each returns what it has to
/// say with its exit code, so a test can call it without a console.
/// </summary>
public static class KindlingCommands
{
    public static (int Code, string Text) Check(string file)
    {
        var source = Read(file);
        if (source.IsError)
        {
            return (1, source.Error!.ToString());
        }

        var compiled = EmberCompiler.Compile(source.Value);
        if (compiled.IsError)
        {
            return (1, compiled.Error!.ToString());
        }

        var program = compiled.Value;
        return (0, $"ok: {program.Schema.Name} ({program.Schema.Fields.Count} fields, {program.Schema.Events.Count} events, {program.Handlers.Count} handlers, {program.Functions.Count} functions, {program.Tests.Count} tests)");
    }

    public static (int Code, string Text) Print(string file)
    {
        var source = Read(file);
        if (source.IsError)
        {
            return (1, source.Error!.ToString());
        }

        var parsed = Parser.Parse(source.Value);
        return parsed.IsError ? (1, ToText(parsed.Error!)) : (0, Printer.Print(parsed.Value));
    }

    /// <summary>Runs the Ember's tests in worlds of their own. A failure names the test, the line and the values.</summary>
    public static (int Code, string Text) Test(string file)
    {
        var source = Read(file);
        if (source.IsError)
        {
            return (1, source.Error!.ToString());
        }

        var compiled = EmberCompiler.Compile(source.Value);
        if (compiled.IsError)
        {
            return (1, compiled.Error!.ToString());
        }

        var report = EmberTestRunner.Run(compiled.Value);
        var text = new StringBuilder();
        foreach (var failure in report.Failures)
        {
            text.Append("failed: ").AppendLine(failure.ToString());
            foreach (var (key, value) in failure.Details.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
            {
                text.Append("    ").Append(key).Append(": ").AppendLine(value);
            }
        }

        text.Append(report);
        return (report.PassedAll ? 0 : 1, text.ToString());
    }

    /// <summary>
    /// The compact catalogue a model or a tool reads before it writes Kindling: the grammar version,
    /// the types, the built-ins and every schema the kernel knows.
    /// </summary>
    public static string SchemaPack()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("format", 1);
            json.WriteString("grammar", BuiltIns.GrammarVersion);
            json.WritePropertyName("types");
            JsonSerializer.Serialize(json, BuiltIns.TypeNames);
            json.WritePropertyName("builtins");
            json.WriteStartArray();
            foreach (var builtIn in BuiltIns.All)
            {
                json.WriteStartObject();
                json.WriteString("name", builtIn.Name);
                json.WritePropertyName("parameters");
                json.WriteStartArray();
                foreach (var (name, type) in builtIn.Parameters)
                {
                    json.WriteStartObject();
                    json.WriteString("name", name);
                    json.WriteString("type", type);
                    json.WriteEndObject();
                }

                json.WriteEndArray();
                json.WriteString("returns", builtIn.Returns);
                json.WriteBoolean("delay", builtIn.Delay);
                json.WriteString("meaning", builtIn.Meaning);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WritePropertyName("schemas");
            json.WriteStartArray();
            foreach (var schema in SchemaRegistry.CreateDefault().Value.All.OrderBy(static s => s.Name, StringComparer.Ordinal))
            {
                SchemaJson.Write(schema, json);
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static Hearth.Kernel.Result<string> Read(string file)
    {
        try
        {
            return (Hearth.Kernel.Result<string>)File.ReadAllText(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Hearth.Kernel.Result<string>.Fail(new HearthError(ErrorCode.NotFound, exception.Message, file));
        }
    }

    private static string ToText(KindlingError error) => $"[ValidationFailed] {error.Message} at {error.Path}. Expected {error.Expected}; found {error.Found}.";
}
