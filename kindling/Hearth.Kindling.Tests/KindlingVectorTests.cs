using System.Text.Json;
using Hearth.Kindling;
using Xunit;

namespace Hearth.Kindling.Tests;

/// <summary>
/// The grammar against its vectors under specs/kindling/vectors. The Door vector is already in
/// canonical form, so parse-then-print must reproduce it byte for byte. Whatever the printer
/// emits must parse again and print the same: the printer is a fixed point of the parser.
/// </summary>
public class KindlingVectorTests
{
    private static string Vectors => Path.Combine(FindRoot(), "specs", "kindling", "vectors");

    [Fact]
    public void The_door_vector_prints_byte_for_byte()
    {
        var source = File.ReadAllText(Path.Combine(Vectors, "door.kindling"));
        var parsed = Parser.Parse(source);
        Assert.True(parsed.IsOk, parsed.Error?.ToString() ?? "ok");

        var printed = Printer.Print(parsed.Value);
        Assert.Equal(source, printed);
    }

    [Fact]
    public void The_printer_is_a_fixed_point_of_the_parser_for_every_vector()
    {
        foreach (var file in Directory.GetFiles(Vectors, "*.kindling").Where(static f => !Path.GetFileName(f).StartsWith("bad-", StringComparison.Ordinal)))
        {
            var source = File.ReadAllText(file);
            var once = Parser.Parse(source);
            Assert.True(once.IsOk, $"{Path.GetFileName(file)}: {once.Error}");
            var printed = Printer.Print(once.Value);

            var twice = Parser.Parse(printed);
            Assert.True(twice.IsOk, $"{Path.GetFileName(file)}: {twice.Error}");
            Assert.Equal(printed, Printer.Print(twice.Value));
        }
    }

    [Fact]
    public void The_door_model_has_every_declaration_in_its_place()
    {
        var pack = Parser.Parse(File.ReadAllText(Path.Combine(Vectors, "door.kindling"))).Value;
        var door = Assert.Single(pack.Embers);

        Assert.Equal("hearth.doors", pack.Name);
        Assert.Equal("Door", door.Name);
        Assert.Equal("hearth.doors.Door", door.SchemaName);
        Assert.Equal(["audio.play"], door.Needs);
        Assert.Equal(["openAngle", "openTime"], door.Params.Select(static p => p.Name));
        Assert.Equal(["locked", "opener"], door.Inputs.Select(static p => p.Name));
        Assert.Equal(["isOpen"], door.Outputs.Select(static p => p.Name));
        Assert.Equal(["onOpened", "onClosed"], door.Events.Select(static e => e.Name));
        Assert.Equal(["who: Resident"], door.Events[0].Params);
        Assert.Empty(door.Events[1].Params);
        Assert.Equal(["open", "lastUser"], door.States.Select(static s => s.Name));
        Assert.All(door.States, s => Assert.Equal(SyncClass.Owner, s.Sync));
        Assert.Equal(["t", "angle"], door.Signals.Select(static s => s.Name));
        Assert.Equal("smooth(open ? 1 : 0, openTime)", door.Signals[0].Default);
        Assert.Equal("t * openAngle", door.Signals[1].Default);
        Assert.Single(door.Drives);
        Assert.Equal("Leaf.rotation", door.Drives[0].Target);
        Assert.Equal("angle", door.Drives[0].Expression);
        Assert.Equal(2, door.Handlers.Count);
        Assert.Equal("Knock.Pressed", door.Handlers[0].Source);
        Assert.Equal("who", door.Handlers[0].Parameter);
        Assert.Null(door.Handlers[0].Guard);
        Assert.Equal("open and lastUser == who", door.Handlers[1].Guard);
        Assert.Contains("else if opener == none or opener == who then toggle(who)", door.Handlers[0].Body);
        Assert.Equal(["toggle", "openFor", "close"], door.Functions.Select(static f => f.Name));
        Assert.Equal(["who"], door.Functions[0].Params);
        var test = Assert.Single(door.Tests);
        Assert.Equal("opens for anyone when unlocked", test.Name);
        Assert.Equal(3, test.Lines.Count);
        Assert.Empty(door.Shapes);
    }

    [Fact]
    public void A_duplicate_name_is_an_error_naming_both_lines()
    {
        var parsed = Parser.Parse(File.ReadAllText(Path.Combine(Vectors, "bad-duplicate.kindling")));
        Assert.True(!parsed.IsOk);
        var error = parsed.Error!;
        Assert.Equal(5, error.At.Line);
        Assert.Contains("declared twice", error.Message);
        Assert.Contains("line 4", error.Message);

    }

    [Fact]
    public void A_keyword_cannot_name_a_value()
    {
        var parsed = Parser.Parse(File.ReadAllText(Path.Combine(Vectors, "bad-keyword.kindling")));
        Assert.True(!parsed.IsOk);
        Assert.Contains("keyword", parsed.Error!.Message);
        Assert.Equal(4, parsed.Error.At.Line);
    }

    [Fact]
    public void A_drive_must_target_a_property_path()
    {
        var parsed = Parser.Parse(File.ReadAllText(Path.Combine(Vectors, "bad-drive.kindling")));
        Assert.True(!parsed.IsOk);
        Assert.Contains("drive writes a property", parsed.Error!.Message);
        Assert.Equal("Component.field := expression", parsed.Error.Expected);
    }

    [Fact]
    public void Parsing_never_throws_on_hostile_input()
    {
        string[] hostile =
        [
            string.Empty, "\n\n\n", "ember", "pack", "pack X", "pack a.b\nember door {", "pack a.b\nember Door { param x: }",
            "pack a.b\nember Door { state s: Bool (sync: sometimes) }", "pack a.b\nember Door { signal s: Bool }",
            "pack a.b\nember Door { param x: Bool (sync: owner) }", "pack a.b\nember Door { on X.y }",
            "pack a.b\nember Door { nonsense }", "pack a.b\nember Door { fun } } }", "// only a comment", "{", "}", "->",
        ];
        foreach (var source in hostile)
        {
            var parsed = Parser.Parse(source);
            Assert.False(parsed.IsOk, $"\"{source}\" parsed");
            Assert.NotNull(parsed.Error);
            Assert.True(parsed.Error!.At.Line >= 1);
        }
    }

    [Fact]
    public void Sync_classes_print_in_lower_case_and_absent_ones_print_nothing()
    {
        var parsed = Parser.Parse(File.ReadAllText(Path.Combine(Vectors, "sync.kindling"))).Value;
        var ember = parsed.Embers[0];
        Assert.Equal([SyncClass.Local, SyncClass.Owner, SyncClass.Keeper, SyncClass.Stream, null], ember.States.Select(static s => s.Sync));

        var printed = Printer.Print(parsed);
        Assert.Contains("state a: Int (sync: local)", printed);
        Assert.Contains("state b: Int (sync: owner)", printed);
        Assert.Contains("state e: Int = 4\n", printed);
    }

    [Fact]
    public void Comments_are_annotations_and_survive_a_round_trip()
    {
        var source = File.ReadAllText(Path.Combine(Vectors, "comments.kindling"));
        var printed = Printer.Print(Parser.Parse(source).Value);
        Assert.Contains("  // How far the hinge goes.\n  param openAngle: Angle = 95 deg", printed);
        Assert.Equal(printed, Printer.Print(Parser.Parse(printed).Value));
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
