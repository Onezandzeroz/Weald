using System.Text.Json;
using Hearth.Kernel.Embers;
using Xunit;

namespace Hearth.Host.Tests;

/// <summary>The `hearth kindling` commands against the reference Ember and the vectors.</summary>
public class KindlingCommandTests
{
    private static string Vectors => Path.Combine(FindRoot(), "specs", "kindling", "vectors");

    [Fact]
    public void Check_compiles_the_door_and_says_what_it_became()
    {
        var (code, text) = KindlingCommands.Check(Path.Combine(Vectors, "door.kindling"));

        Assert.Equal(0, code);
        Assert.Equal("ok: hearth.doors.Door (8 fields, 2 events, 2 handlers, 3 functions, 1 tests)", text);
    }

    [Fact]
    public void Check_reports_a_typed_error_with_its_position()
    {
        var (code, text) = KindlingCommands.Check(Path.Combine(Vectors, "bad-expression.kindling"));

        Assert.Equal(1, code);
        Assert.StartsWith("[ValidationFailed]", text);
        Assert.Contains("at line:", text);
    }

    [Fact]
    public void Print_parses_and_prints_canonically()
    {
        var door = Path.Combine(Vectors, "door.kindling");
        var (code, printed) = KindlingCommands.Print(door);

        Assert.Equal(0, code);
        var again = KindlingCommands.Print(door);
        Assert.Equal(printed, again.Text);
        Assert.Contains("on Knock.pressed(who) ->", printed);
        Assert.Contains("fun toggle(who) { if open { close() } else { openFor(who) } }", printed);
    }

    [Fact]
    public void Test_passes_the_doors_own_test()
    {
        var (code, text) = KindlingCommands.Test(Path.Combine(Vectors, "door.kindling"));

        Assert.Equal(0, code);
        Assert.Equal("Door: 1 of 1 test(s) passed", text.Trim());
    }

    [Fact]
    public void Test_names_the_failing_test_its_line_and_the_values()
    {
        var file = Path.Combine(Path.GetTempPath(), $"hearth-failing-{Guid.NewGuid():N}.kindling");
        File.WriteAllText(file, """
            pack hearth.failing

            ember Failing {
              state n: Int = 0
              event go
              on go -> n := n + 1
              test "adds one" {
                when go()
                expect n == 2
              }
            }
            """);
        try
        {
            var (code, text) = KindlingCommands.Test(file);

            Assert.Equal(1, code);
            Assert.Contains("failed: adds one (line 9): The expression does not hold: false.", text);
            Assert.Contains("expected: true", text);
            Assert.Contains("found: false", text);
            Assert.EndsWith("Failing: 0 of 1 test(s) passed", text.Trim());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Schema_pack_lists_the_grammar_its_built_ins_and_the_schemas()
    {
        using var json = JsonDocument.Parse(KindlingCommands.SchemaPack());
        var root = json.RootElement;

        Assert.Equal(1, root.GetProperty("format").GetInt32());
        Assert.Equal("1", root.GetProperty("grammar").GetString());
        Assert.Contains("Angle", root.GetProperty("types").EnumerateArray().Select(static t => t.GetString()));
        var builtIns = root.GetProperty("builtins").EnumerateArray().ToArray();
        Assert.Contains(builtIns, static b => b.GetProperty("name").GetString() == "smooth" && b.GetProperty("delay").GetBoolean());
        Assert.Contains(builtIns, static b => b.GetProperty("name").GetString() == "now" && b.GetProperty("parameters").GetArrayLength() == 0);
        Assert.Equal(BuiltIns.All.Count, builtIns.Length);
        var schemas = root.GetProperty("schemas").EnumerateArray().Select(static s => s.GetProperty("name").GetString()).ToArray();
        Assert.Contains("core.entity", schemas);
        Assert.Contains("core.mesh", schemas);
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Hearth.slnx not found");
    }
}
