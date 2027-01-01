using Hearth.Kindling;
using Hearth.Kindling.Grammar;
using Xunit;

namespace Hearth.Kindling.Tests;

/// <summary>The expression and statement parser over the vectors: trees, spans and canonical printing.</summary>
public class SyntaxTests
{
    private static string Vectors => Path.Combine(FindRoot(), "specs", "kindling", "vectors");

    private static Ember Load(string file) => Parser.Parse(File.ReadAllText(Path.Combine(Vectors, file))).Value.Embers[0];

    private static Expr ExprOf(ValueDecl value) => Syntax.ParseExpression(value.Default!, value.TextAt!.Value).Value;

    [Fact]
    public void Every_good_vector_parses_down_to_its_last_token()
    {
        var failures = new List<string>();
        foreach (var file in Directory.GetFiles(Vectors, "*.kindling").Where(static f => !Path.GetFileName(f).StartsWith("bad-", StringComparison.Ordinal)))
        {
            var pack = Parser.Parse(File.ReadAllText(file)).Value;
            failures.AddRange(pack.Embers.SelectMany(static ember => Faults(ember)));
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void The_doors_signals_are_the_trees_the_design_draws()
    {
        var door = Load("door.kindling");

        var smooth = Assert.IsType<CallExpr>(ExprOf(door.Signals[0]));
        Assert.Equal("smooth", smooth.Name);
        Assert.Null(smooth.Receiver);
        var conditional = Assert.IsType<ConditionalExpr>(smooth.Args[0]);
        Assert.Equal("open", Assert.IsType<NameExpr>(conditional.Condition).Name);
        Assert.Equal(1.0, Assert.IsType<NumberExpr>(conditional.Then).Value);
        Assert.Equal(0.0, Assert.IsType<NumberExpr>(conditional.Else).Value);
        Assert.Equal("openTime", Assert.IsType<NameExpr>(smooth.Args[1]).Name);
        Assert.Equal("smooth(open ? 1 : 0, openTime)", Syntax.Print(smooth));
        Assert.Equal(new Span(20, 21), smooth.At);

        var product = Assert.IsType<BinaryExpr>(ExprOf(door.Signals[1]));
        Assert.Equal(BinaryOp.Multiply, product.Op);
        Assert.Equal(new Span(21, 25), product.At);
        Assert.Equal("t * openAngle", Syntax.Print(product));
        Assert.Equal(new Span(23, 26), door.Drives[0].ExpressionAt);
        Assert.Equal("angle", Syntax.Print(Syntax.ParseExpression(door.Drives[0].Expression, door.Drives[0].ExpressionAt).Value));

        var handler = door.Handlers[0];
        Assert.Null(handler.GuardAt);
        var body = Assert.IsType<BlockStmt>(Syntax.ParseStatements(handler.Origin!).Value);
        var branch = Assert.IsType<IfStmt>(Assert.Single(body.Body));
        Assert.Equal("locked", Assert.IsType<NameExpr>(branch.Condition).Name);
        Assert.Equal("status := \"locked\"", Syntax.Print(branch.Then));
        var otherwise = Assert.IsType<IfStmt>(branch.Else);
        var guard = Assert.IsType<BinaryExpr>(otherwise.Condition);
        Assert.Equal(BinaryOp.Or, guard.Op);
        Assert.Equal("opener == none", Syntax.Print(guard.Left));
        Assert.Equal("toggle(who)", Syntax.Print(Assert.IsType<CallStmt>(otherwise.Then).Call));
        Assert.Equal("if locked then status := \"locked\" else if opener == none or opener == who then toggle(who)", Syntax.Print(Assert.Single(body.Body)));
        Assert.Equal(new Span(26, 5), branch.At);
        Assert.Equal(new Span(28, 39), door.Handlers[1].GuardAt);
        Assert.Equal("open and lastUser == who", Syntax.Print(Syntax.ParseExpression(door.Handlers[1].Guard!, door.Handlers[1].GuardAt!.Value).Value));
    }

    [Fact]
    public void The_doors_functions_and_test_lines_parse()
    {
        var door = Load("door.kindling");

        var toggle = Syntax.ParseBlock(door.Functions[0].Origin!).Value;
        Assert.Equal("{\n  if open {\n    close()\n  } else {\n    openFor(who)\n  }\n}", Syntax.Print(toggle));

        var openFor = Assert.IsType<BlockStmt>(Syntax.ParseBlock(door.Functions[1].Origin!).Value);
        Assert.Equal(3, openFor.Body.Count);
        Assert.Equal(["open := true", "lastUser := who", "onOpened(who)"], openFor.Body.Select(Syntax.Print));

        var test = door.Tests[0];
        var spans = Spans(test.Origin!, test.Lines);
        Assert.Equal(new Span(36, 5), spans[0]);
        var steps = test.Lines.Select((line, index) => Syntax.ParseTestStep(line, spans[index]).Value).ToArray();
        var given = Assert.IsType<GivenStep>(steps[0]);
        Assert.Equal(["locked", "opener"], given.Values.Select(static v => v.Name));
        var when = Assert.IsType<WhenStep>(steps[1]);
        Assert.Equal("pressed", when.Call.Name);
        Assert.Equal("Knock", Assert.IsType<NameExpr>(when.Call.Receiver).Name);
        Assert.Equal(new Span(37, 25), Assert.IsType<NameExpr>(when.Call.Args[0]).At);
        var expect = Assert.IsType<ExpectStep>(steps[2]);
        Assert.Equal(["open == true", "onOpened(alice)"], expect.Values.Select(Syntax.Print));
    }

    [Fact]
    public void Printing_reproduces_the_tree_it_printed()
    {
        string[] expressions =
        [
            "1 + 2 * 3", "(1 + 2) * 3", "a - (b - c)", "a - b - c", "-x * y", "-(x + y)", "a or b and not c", "(a or b) and c",
            "not a == b", "not (a and b)", "a < b or c >= d", "a ? b : c ? d : e", "(a ? b : c) ? d : e", "a ? b ? c : d : e",
            "Knock.pressed(who, 1 + 2)", "who.displayName", "position.y", "a.b.c(d).e", "#ff8800", "#ff8800c0", "1.5 rad", "120 ms", "95 deg",
            "\"a \\\"quoted\\\" word\"", "1e-3", "use ambient", "sample(a ? 1 : 0)", "a + (b ? c : d)", "(a ? b : c) + d",
        ];

        foreach (var text in expressions)
        {
            var parsed = Syntax.ParseExpression(text, new Span(3, 7));
            Assert.True(parsed.IsOk, $"{text}: {parsed.Error}");
            var printed = Syntax.Print(parsed.Value);
            Assert.Equal(printed, Syntax.Print(Syntax.ParseExpression(printed, new Span(3, 7)).Value));
            Assert.True(parsed.Value.At == new Span(3, 7), $"{text}: root span {parsed.Value.At}");
        }

        static string Round(string text) => Syntax.Print(Syntax.ParseExpression(text, new Span(1, 1)).Value);
        Assert.Equal("(1 + 2) * 3", Round("(1 + 2) * 3"));
        Assert.Equal("1 + 2 * 3", Round("1 + (2 * 3)"));
        Assert.Equal("not a == b", Round("not (a == b)"));
        Assert.Equal("a ? b : c ? d : e", Round("a ? b : (c ? d : e)"));
        Assert.Equal("(a ? b : c) ? d : e", Round("(a ? b : c) ? d : e"));
        Assert.Equal("a - (b - c)", Round("a - (b - c)"));
        Assert.Equal("-(x + y)", Round("-(x + y)"));
        Assert.Equal("not (a and b)", Round("!(a and b)"));
        Assert.Equal("a.b.c(d).e", Round("a.b.c(d).e"));
        Assert.Equal("#ff8800c0", Round("#ff8800c0"));
    }

    [Fact]
    public void A_fault_names_its_line_and_column()
    {
        var crooked = Load("bad-expression.kindling");

        var sum = Syntax.ParseExpression(crooked.Params[0].Default!, crooked.Params[0].TextAt!.Value);
        Assert.True(sum.IsError);
        Assert.Equal(new Span(4, 23), sum.Error!.At);
        Assert.Contains("does not start an expression", sum.Error.Message);

        var smooth = Syntax.ParseExpression(crooked.Signals[0].Default!, crooked.Signals[0].TextAt!.Value);
        Assert.True(smooth.IsError);
        Assert.Equal(new Span(6, 33), smooth.Error!.At);
        Assert.Equal(":", smooth.Error.Expected);

        var unterminated = Syntax.ParseExpression("\"abc", new Span(9, 3));
        Assert.True(unterminated.IsError);
        Assert.Equal(new Span(9, 3), unterminated.Error!.At);

        var bananas = Syntax.ParseExpression("95 bananas", new Span(1, 1));
        Assert.True(bananas.IsError);
        Assert.Contains("bananas", bananas.Error!.Message);
        Assert.True(Syntax.ParseExpression("#ff88", new Span(1, 1)).IsError);
        Assert.True(Syntax.ParseExpression("a < b == c", new Span(1, 1)).IsError);
        Assert.True(Syntax.ParseExpression("open := 1", new Span(1, 1)).IsError);
        Assert.True(Syntax.ParseExpression("Alice", new Span(1, 1)).IsError);
    }

    [Fact]
    public void Statements_parse_in_every_form_and_print_canonically()
    {
        var flow = Load("statements.kindling");

        var step = Syntax.ParseBlock(flow.Functions[0].Origin!).Value;
        Assert.Equal("{\n  if count < 3 {\n    count := count + 1\n  } else {\n    status := \"done\"\n    done(total)\n  }\n}", Syntax.Print(step));

        var spin = Assert.IsType<BlockStmt>(Syntax.ParseBlock(flow.Functions[1].Origin!).Value);
        var loop = Assert.IsType<WhileStmt>(Assert.Single(spin.Body));
        Assert.Equal("count < limit", Syntax.Print(loop.Condition));
        Assert.Equal(new Span(19, 5), loop.At);
        var inside = Assert.IsType<BlockStmt>(loop.Body).Body;
        Assert.IsType<ContinueStmt>(Assert.Single(Assert.IsType<BlockStmt>(Assert.IsType<IfStmt>(inside[1]).Then).Body));
        Assert.Equal(3, inside.Count);

        var safe = Assert.IsType<BlockStmt>(Syntax.ParseBlock(flow.Functions[2].Origin!).Value);
        var guard = Assert.IsType<TryStmt>(Assert.Single(safe.Body));
        Assert.Equal("e", guard.ErrorName);
        Assert.Equal("status := e.message", Syntax.Print(Assert.Single(guard.Recover.Body)));

        var reset = flow.Handlers[1];
        var resetBody = Assert.IsType<BlockStmt>(Syntax.ParseStatements(reset.Origin!).Value);
        Assert.Equal(["count := 0", "status := \"reset\""], resetBody.Body.Select(Syntax.Print));
        Assert.Equal(new Span(11, 5), resetBody.Body[0].At);
        Assert.Equal(new Span(12, 5), resetBody.Body[1].At);
    }

    [Fact]
    public void A_statement_fault_names_its_span()
    {
        Assert.Equal(new Span(4, 10), Syntax.ParseExpression("a +", new Span(4, 7)).Error!.At);

        var then = Syntax.ParseStatements(new BodySource(12, 5, "if a then\n  b := 1"));
        Assert.True(then.IsError);
        Assert.Equal(new Span(12, 14), then.Error!.At);

        var dangling = Syntax.ParseStatements(new BodySource(3, 1, "x := 1\nelse y := 2"));
        Assert.True(dangling.IsError);
        Assert.Equal("a statement", dangling.Error!.Expected);

        var missing = Syntax.ParseStatements(new BodySource(3, 1, "count := "));
        Assert.True(missing.IsError);
        Assert.Equal(new Span(3, 10), missing.Error!.At);

        var unterminated = Syntax.ParseStatements(new BodySource(7, 3, "if a { b := 1"));
        Assert.True(unterminated.IsError);
        Assert.Equal("}", unterminated.Error!.Expected);
    }

    [Fact]
    public void Parsing_never_throws_on_hostile_input()
    {
        const int seed = 20261231;
        var random = new Random(seed);
        string[] pieces = ["if", "then", "else", "while", "foreach", "in", "try", "recover", "(", ")", "{", "}", "[", "]", ":=", "->", "==", "?", ":", "+", "-", "*", "/", "%", "!", "not", "and", "or", "a", "B.x", "\"s", "\"t\"", "1", "0.5", "95 deg", "#abc", "//", ";", "\n", " ", "\t", "use", "none", "λ", "@", "\\"];

        var expressions = 0;
        for (var i = 0; i < 3000; i++)
        {
            var text = string.Join(string.Empty, Enumerable.Range(0, random.Next(0, 12)).Select(_ => pieces[random.Next(pieces.Length)]));
            expressions += Syntax.ParseExpression(text, new Span(1, 1)).IsOk ? 1 : 0;
            _ = Syntax.ParseStatements(new BodySource(1, 1, text));
            _ = Syntax.ParseBlock(new BodySource(1, 1, text));
            _ = Syntax.ParseTestStep(text, new Span(1, 1));
        }

        Assert.True(expressions > 100, $"only {expressions} random texts parsed as expressions");
    }

    private static IEnumerable<string> Faults(Ember ember)
    {
        foreach (var value in ember.Params.Concat(ember.Inputs).Concat(ember.Outputs).Concat(ember.States).Concat(ember.Signals))
        {
            if (value.Default is { } text && value.TextAt is { } at && Syntax.ParseExpression(text, at) is { IsError: true } fault)
            {
                yield return $"{ember.Name}.{value.Name}: {fault.Error}";
            }
        }

        foreach (var drive in ember.Drives)
        {
            if (Syntax.ParseExpression(drive.Expression, drive.ExpressionAt) is { IsError: true } fault)
            {
                yield return $"{ember.Name}.drive {drive.Target}: {fault.Error}";
            }
        }

        foreach (var handler in ember.Handlers)
        {
            if (handler.Guard is { } guard && handler.GuardAt is { } at && Syntax.ParseExpression(guard, at) is { IsError: true } guardFault)
            {
                yield return $"{ember.Name}.on {handler.Source}: {guardFault.Error}";
            }

            if (Syntax.ParseStatements(handler.Origin!) is { IsError: true } body)
            {
                yield return $"{ember.Name}.on {handler.Source}: {body.Error}";
            }
        }

        foreach (var function in ember.Functions)
        {
            if (Syntax.ParseBlock(function.Origin!) is { IsError: true } body)
            {
                yield return $"{ember.Name}.fun {function.Name}: {body.Error}";
            }
        }

        foreach (var test in ember.Tests)
        {
            var spans = Spans(test.Origin!, test.Lines);
            for (var i = 0; i < test.Lines.Count; i++)
            {
                if (Syntax.ParseTestStep(test.Lines[i], spans[i]) is { IsError: true } fault)
                {
                    yield return $"{ember.Name}.test \"{test.Name}\": {fault.Error}";
                }
            }
        }
    }

    /// <summary>The spans of a test's lines, each found in the test's source after the one before it.</summary>
    private static Span[] Spans(BodySource origin, IReadOnlyList<string> lines)
    {
        var raw = origin.Text.Split('\n');
        var spans = new Span[lines.Count];
        var from = 1;
        for (var i = 0; i < lines.Count; i++)
        {
            var at = Array.FindIndex(raw, from, line => line.Trim() == lines[i]);
            Assert.True(at >= 0, $"\"{lines[i]}\" is not in the test's source");
            spans[i] = new Span(origin.FirstLine + at, raw[at].IndexOf(lines[i], StringComparison.Ordinal) + 1);
            from = at + 1;
        }

        return spans;
    }

    [Fact]
    public void A_provide_declaration_and_a_dotted_use_parse_and_print()
    {
        var source = File.ReadAllText(Path.Combine(Vectors, "context.kindling"));
        var parsed = Parser.Parse(source);
        Assert.True(parsed.IsOk, parsed.ToString());
        var trim = parsed.Value.Embers[0];

        Assert.Equal(["outfit.collar", "world.rules.maxSpeed"], trim.Provides.Select(static p => p.Name));
        Assert.Equal("#2a4d69", trim.Provides[0].Default);
        Assert.Equal(new Span(6, 34), trim.Provides[0].TextAt!.Value);

        // A test provides a context value through a given with a dotted name.
        var given = (GivenStep)Syntax.ParseTestStep("given outfit.accent = #ff0000, trim = false", new Span(12, 3)).Value;
        Assert.Equal(["outfit.accent", "trim"], given.Values.Select(static v => v.Name));

        var accent = Syntax.ParseExpression("use outfit.accent", new Span(10, 26)).Value;
        Assert.Equal(new UseExpr("outfit.accent", new Span(10, 26)), accent);
        Assert.Equal("use outfit.accent", Syntax.Print(accent));

        var printed = Printer.Print(parsed.Value);
        Assert.Equal(source, printed);
        Assert.Equal(printed, Printer.Print(Parser.Parse(printed).Value));
    }

    [Fact]
    public void Collection_literals_and_a_budget_parse_and_print()
    {
        var source = File.ReadAllText(Path.Combine(Vectors, "collections.kindling"));
        var parsed = Parser.Parse(source);
        Assert.True(parsed.IsOk, parsed.ToString());
        var tray = parsed.Value.Embers[0];

        Assert.Equal(new Budget(64, null), tray.States.Single(static s => s.Name == "items").Budget);
        Assert.Equal(new Budget(16, 1024), tray.States.Single(static s => s.Name == "prices").Budget);
        Assert.Null(tray.States.Single(static s => s.Name == "locks").Budget);

        Assert.Equal("[1, 2, 3]", Syntax.Print(Syntax.ParseExpression("[1, 2, 3]", new Span(1, 1)).Value));
        Assert.Equal("{\"a\": 1, \"b\": [2]}", Syntax.Print(Syntax.ParseExpression("{\"a\": 1, \"b\": [2]}", new Span(1, 1)).Value));

        var printed = Printer.Print(parsed.Value);
        Assert.Equal(source, printed);
        Assert.Equal(source, Printer.Print(Parser.Parse(printed).Value));

        var attributes = Parser.Parse("pack hearth.x\n\nember E {\n  state xs: List(Int) (sync: owner, max: 4, bytes: 256) = []\n}\n");
        Assert.True(attributes.IsOk, attributes.ToString());
        Assert.Contains("state xs: List(Int) (sync: owner, max: 4, bytes: 256) = []", Printer.Print(attributes.Value));

        var bad = Parser.Parse("pack hearth.x\n\nember E {\n  state xs: List(Int) (most: 4) = []\n}\n");
        Assert.True(bad.IsError);

        var keyless = Syntax.ParseExpression("{1: 2}", new Span(1, 1));
        Assert.True(keyless.IsError);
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
