using System.Text;
using System.Text.RegularExpressions;

namespace Hearth.Kindling;

/// <summary>Minimal result type so this leaf links nothing else.</summary>
public readonly struct Result<T>
{
    private Result(T value, KindlingError? error)
    {
        Value = value;
        Error = error;
    }

    public T Value { get; }

    public KindlingError? Error { get; }

    public bool IsOk => Error is null;

    public bool IsError => Error is not null;

    public static Result<T> Ok(T value) => new(value, null);

    public static Result<T> Fail(KindlingError error) => new(default!, error);

    /// <summary>A plain value is a successful result where one is expected.</summary>
    public static implicit operator Result<T>(T value) => Ok(value);
}

/// <summary>
/// The structure parser. It reads every typed name an Ember declares and keeps expressions and
/// bodies verbatim with their span. It never throws for bad input: a failure is a KindlingError.
/// </summary>
public static class Parser
{
    private static readonly Regex Identifier = new(@"^[a-z][A-Za-z0-9_]*$", RegexOptions.Compiled);

    private static readonly Regex TypeName = new(@"^[A-Z][A-Za-z0-9_]*(\.[A-Z][A-Za-z0-9_]*)*$", RegexOptions.Compiled);

    private static readonly Regex PackName = new(@"^[a-z][a-z0-9]*(\.[a-z][A-Za-z0-9]*)+$", RegexOptions.Compiled);

    private static readonly Regex PropertyPath = new(@"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$", RegexOptions.Compiled);

    /// <summary>`name: Type (attribute: value, ...) = default`. A type may take arguments, as `Dictionary(String, Int)` does; an attribute is `sync`, `max` or `bytes`. Groups: the name, the type, the attributes, the default.</summary>
    private static readonly Regex ValueLine = new(@"^([a-z][A-Za-z0-9_]*)\s*:\s*([A-Z][A-Za-z0-9_]*(?:\.[A-Z][A-Za-z0-9_]*)*(?:\((?:[^()]|\([^()]*\))*\))?)\s*(?:\(((?:sync|max|bytes)\s*:\s*\w+(?:\s*,\s*(?:sync|max|bytes)\s*:\s*\w+)*)\))?\s*(?:=\s*(.*))?$", RegexOptions.Compiled);

    private static readonly Regex EventLine = new(@"^([a-z][A-Za-z0-9_]*)\s*(?:\((.*)\))?$", RegexOptions.Compiled);

    /// <summary>`outfit.accent: Colour = #2a4d69`: a dotted lowerCamel name, then a type, then the value it provides.</summary>
    private static readonly Regex ProvideLine = new(@"^([a-z][A-Za-z0-9_]*(?:\.[a-z][A-Za-z0-9_]*)*)\s*:\s*([A-Z][A-Za-z0-9_]*(?:\.[A-Z][A-Za-z0-9_]*)*)\s*=\s*(.+)$", RegexOptions.Compiled);

    /// <summary>`Knock.pressed` or `Proximity.residentLeft` (a component's event: an UpperCamel source, then a lowerCamel event) or `rung` (one of this Ember's own events, lowerCamel). Groups: source, its event, a local event, the parameter.</summary>
    private static readonly Regex HandlerHead = new(@"^(?:([A-Z][A-Za-z0-9_]*)\.([A-Za-z][A-Za-z0-9_]*)|([a-z][A-Za-z0-9_]*))\s*(?:\(\s*([a-z][A-Za-z0-9_]*)\s*\))?$", RegexOptions.Compiled);

    private static readonly Regex FunctionLine = new(@"^([a-z][A-Za-z0-9_]*)\s*(?:\(((?:[^()]|\([^()]*\))*)\))?\s*(.*)$", RegexOptions.Compiled);

    private static readonly Regex TestHead = new(@"^""([^""]*)""\s*\{", RegexOptions.Compiled);

    /// <summary>Parses a Kindling file.</summary>
    public static Result<Pack> Parse(string source)
    {
        var lines = source.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        string? pack = null;
        var embers = new List<Ember>();
        var pending = new List<Comment>();
        for (var i = 0; i < lines.Length;)
        {
            var line = lines[i];
            var text = line.Trim();
            if (text.Length == 0)
            {
                i++;
                continue;
            }

            if (text.StartsWith("//", StringComparison.Ordinal))
            {
                pending.Add(Comment(At(lines, i), text));
                i++;
                continue;
            }

            var keyword = FirstWord(text);
            var rest = AfterFirstWord(text);
            if (keyword == "pack")
            {
                var name = rest.TrimEnd('{').Trim();
                if (!PackName.IsMatch(name))
                {
                    return Result<Pack>.Fail(new KindlingError("A pack name is lowercase and dotted, like hearth.doors.", At(lines, i), "a pack name", name));
                }

                pack = name;
                i++;
                continue;
            }

            if (keyword == "ember")
            {
                if (pack is null)
                {
                    return Result<Pack>.Fail(new KindlingError("An Ember needs a pack before it: `pack hearth.doors` first.", At(lines, i), "pack", text));
                }

                var parsed = ParseEmber(lines, i, pack, pending);
                if (parsed.Error is not null)
                {
                    return Result<Pack>.Fail(parsed.Error);
                }

                pending = [];
                embers.Add(parsed.Ember!);
                i = parsed.Next;
                continue;
            }

            return Result<Pack>.Fail(new KindlingError("Expected `pack` or `ember`.", At(lines, i), "pack or ember", text));
        }

        return pack is null
            ? Result<Pack>.Fail(new KindlingError("A Kindling file starts with a pack declaration.", new Span(1, 1), "pack", null))
            : Result<Pack>.Ok(new Pack(pack, embers));
    }

    private sealed record EmberResult(Ember? Ember, int Next, KindlingError? Error);

    private static EmberResult ParseEmber(string[] lines, int start, string pack, List<Comment> pending)
    {
        var header = lines[start].Trim();
        var name = header[5..].Trim().TrimEnd('{').Trim();
        if (!TypeName.IsMatch(name))
        {
            return new EmberResult(null, start + 1, new KindlingError($"Ember name \"{name}\" is UpperCamel.", At(lines, start), "an UpperCamel name", name));
        }

        var ember = new Ember(name, pack, $"{pack}.{name}", At(lines, start));
        foreach (var c in pending)
        {
            ember.Comments.Add((null, c));
        }

        var declared = new Dictionary<string, int>(StringComparer.Ordinal);
        var comments = new List<Comment>();
        var i = start + 1;
        while (i < lines.Length)
        {
            var line = lines[i];
            var text = line.Trim();
            if (text.Length == 0)
            {
                i++;
                continue;
            }

            if (text == "}")
            {
                Flush(ember, comments, null);
                return new EmberResult(ember, i + 1, null);
            }

            if (text.StartsWith("//", StringComparison.Ordinal))
            {
                comments.Add(Comment(At(lines, i), text));
                i++;
                continue;
            }

            var keyword = FirstWord(text);
            var rest = AfterFirstWord(text);
            var at = At(lines, i);
            KindlingError? CheckUnique(string valueName)
            {
                if (Keywords.Reserved.Contains(valueName))
                {
                    return new KindlingError($"\"{valueName}\" is a keyword; it cannot name a value.", at, "a name that is not a keyword", valueName);
                }

                if (declared.TryGetValue(valueName, out var first))
                {
                    return new KindlingError($"\"{valueName}\" is declared twice: first at line {first}.", at, "a name declared once", valueName);
                }

                declared[valueName] = at.Line;
                return null;
            }

            switch (keyword)
            {
                case "needs":
                {
                    var list = rest.Trim();
                    if (!list.StartsWith('[') || !list.EndsWith(']'))
                    {
                        return Bad(at, "`needs` takes a list in square brackets.", "[call, call]", list);
                    }

                    ember.Needs.AddRange(SplitList(list[1..^1]));
                    Flush(ember, comments, null);
                    break;
                }

                case "implements":
                    ember.Implements.AddRange(SplitList(rest));
                    Flush(ember, comments, null);
                    break;

                case "param" or "input" or "output" or "state" or "signal":
                {
                    var m = ValueLine.Match(rest);
                    if (!m.Success)
                    {
                        return Bad(at, $"A {keyword} is `{keyword} name: Type` with an optional default.", $"{keyword} name: Type", rest);
                    }

                    var valueName = m.Groups[1].Value;
                    if (!Identifier.IsMatch(valueName))
                    {
                        return Bad(at, $"\"{valueName}\" is not lowerCamel.", "a lowerCamel name", valueName);
                    }

                    if (CheckUnique(valueName) is { } clash)
                    {
                        return new EmberResult(null, i + 1, clash);
                    }

                    SyncClass? sync = null;
                    int? max = null;
                    long? bytes = null;
                    foreach (var attribute in (m.Groups[3].Success ? m.Groups[3].Value : string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                    {
                        var pair = attribute.Split(':', StringSplitOptions.TrimEntries);
                        if (pair.Length != 2)
                        {
                            return Bad(at, "An attribute is `sync: owner`, `max: 64` or `bytes: 8192`.", "sync: ... | max: ... | bytes: ...", attribute);
                        }

                        switch (pair[0])
                        {
                            case "sync" when keyword == "state" && Enum.TryParse<SyncClass>(pair[1], true, out var parsedSync) && Enum.IsDefined(parsedSync):
                                sync = parsedSync;
                                break;
                            case "sync":
                                return Bad(at, keyword == "state" ? "A sync class is one of local, owner, keeper or stream." : "Only state declares a sync class.",
                                    keyword == "state" ? "sync: local|owner|keeper|stream" : $"no (sync: ...) on a {keyword}", pair[1]);
                            case "max" when int.TryParse(pair[1], out var most) && most >= 1:
                                max = most;
                                break;
                            case "bytes" when long.TryParse(pair[1], out var size) && size >= 1:
                                bytes = size;
                                break;
                            default:
                                return Bad(at, $"An attribute is `sync: owner`, `max: 64` or `bytes: 8192`, and \"{attribute}\" is not one.", "sync: ... | max: ... | bytes: ...", attribute);
                        }
                    }

                    var budget = max is null && bytes is null ? null : new Budget(max, bytes);

                    var hasDefault = m.Groups[4].Success && m.Groups[4].Value.Trim().Length > 0;
                    if (keyword == "signal" && !hasDefault)
                    {
                        return Bad(at, "A signal describes its value with `=`.", "= expression", rest);
                    }

                    var decl = new ValueDecl(
                        keyword switch { "param" => PortKind.Param, "input" => PortKind.Input, "output" => PortKind.Output, "state" => PortKind.State, _ => PortKind.Signal },
                        valueName, m.Groups[2].Value, hasDefault ? m.Groups[4].Value.Trim() : null, sync, at, budget)
                    {
                        TextAt = hasDefault ? Column(lines[i], m.Groups[4].Value.Trim(), at) : null,
                    };
                    (keyword switch
                    {
                        "param" => ember.Params, "input" => ember.Inputs, "output" => ember.Outputs, "state" => ember.States, _ => ember.Signals,
                    }).Add(decl);
                    Flush(ember, comments, valueName);
                    break;
                }

                case "provide":
                {
                    var m = ProvideLine.Match(rest);
                    if (!m.Success)
                    {
                        return Bad(at, "A provide is `provide name: Type = value`, and its name may be dotted: outfit.accent.", "provide name: Type = value", rest);
                    }

                    if (CheckUnique(m.Groups[1].Value) is { } clash)
                    {
                        return new EmberResult(null, i + 1, clash);
                    }

                    ember.Provides.Add(new ProvideDecl(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value.Trim(), at)
                    {
                        TextAt = Column(lines[i], m.Groups[3].Value.Trim(), at),
                    });
                    Flush(ember, comments, m.Groups[1].Value);
                    break;
                }

                case "event":
                {
                    var m = EventLine.Match(rest);
                    if (!m.Success)
                    {
                        return Bad(at, "An event is `event name` or `event name(who: Resident)`.", "event name", rest);
                    }

                    if (CheckUnique(m.Groups[1].Value) is { } clash)
                    {
                        return new EmberResult(null, i + 1, clash);
                    }

                    // Event parameters carry their types on the wire to a reader: `who: Resident`.
                    var parameters = m.Groups[2].Success ? SplitList(m.Groups[2].Value).ToArray() : [];
                    ember.Events.Add(new EventDecl(m.Groups[1].Value, parameters, at));
                    Flush(ember, comments, m.Groups[1].Value);
                    break;
                }

                case "drive":
                {
                    var parts = rest.Split(":=", 2, StringSplitOptions.TrimEntries);
                    if (parts.Length != 2 || !PropertyPath.IsMatch(parts[0]))
                    {
                        return Bad(at, "A drive writes a property: `drive Component.field := expression`.", "Component.field := expression", rest);
                    }

                    ember.Drives.Add(new DriveDecl(parts[0], parts[1], at) { ExpressionAt = Column(lines[i], parts[1], at) });
                    Flush(ember, comments, null);
                    break;
                }

                case "on":
                {
                    var arrow = rest.IndexOf("->", StringComparison.Ordinal);
                    if (arrow < 0)
                    {
                        return Bad(at, "A handler ends its first line with `->`.", "->", rest);
                    }

                    var head = rest[..arrow].Trim();
                    var guardAt = head.IndexOf(" when ", StringComparison.Ordinal);
                    var guard = guardAt >= 0 ? head[(guardAt + 6)..].Trim() : null;
                    var sourcePart = guardAt >= 0 ? head[..guardAt].Trim() : head;
                    var hm = HandlerHead.Match(sourcePart);
                    if (!hm.Success)
                    {
                        return Bad(at, "A handler is `on Source.event(who)` or `on localEvent`.", "on Source.event", sourcePart);
                    }

                    var (body, next, source) = TakeArrowBody(lines, i, IndentOf(lines[i]));
                    var headSource = hm.Groups[1].Success ? $"{hm.Groups[1].Value}.{hm.Groups[2].Value}" : hm.Groups[3].Value;
                    ember.Handlers.Add(new HandlerDecl(headSource, hm.Groups[4].Success ? hm.Groups[4].Value : null, guard, body, at)
                    {
                        GuardAt = guard is null ? null : Column(lines[i], guard, at),
                        Origin = source,
                    });
                    Flush(ember, comments, null);
                    i = next;
                    continue;
                }

                case "fun":
                {
                    var m = FunctionLine.Match(rest);
                    if (!m.Success)
                    {
                        return Bad(at, "A function is `fun name(a, b) { ... }`.", "fun name", rest);
                    }

                    if (CheckUnique(m.Groups[1].Value) is { } clash)
                    {
                        return new EmberResult(null, i + 1, clash);
                    }

                    var parameters = m.Groups[2].Success ? SplitList(m.Groups[2].Value).ToArray() : [];
                    var (body, next, source) = TakeBracedBody(lines, i, IndentOf(lines[i]) + text.IndexOf('{'));
                    ember.Functions.Add(new FunctionDecl(m.Groups[1].Value, parameters, body, at) { Origin = source });
                    Flush(ember, comments, m.Groups[1].Value);
                    i = next;
                    continue;
                }

                case "test":
                {
                    var m = TestHead.Match(rest);
                    if (!m.Success)
                    {
                        return Bad(at, "A test is `test \"name\" { ... }`.", "test \"name\" {", rest);
                    }

                    var (body, next, source) = TakeBracedBody(lines, i, IndentOf(lines[i]) + text.IndexOf('{'));
                    ember.Tests.Add(new TestDecl(m.Groups[1].Value, InsideBraces(body), at) { Origin = source });
                    Flush(ember, comments, null);
                    i = next;
                    continue;
                }

                case "shape":
                {
                    var open = text.IndexOf('{');
                    if (open < 0)
                    {
                        return Bad(at, "A shape block is `shape(a, b) { ... }`.", "shape {", rest);
                    }

                    var parameters = rest.StartsWith('(') && rest.IndexOf(')') is var close and >= 0 ? SplitList(rest[1..close]).ToArray() : [];
                    var (body, next, _) = TakeBracedBody(lines, i, IndentOf(lines[i]) + open);
                    ember.Shapes.Add(new ShapeDecl(parameters, InsideBraces(body), at));
                    Flush(ember, comments, null);
                    i = next;
                    continue;
                }

                default:
                    return Bad(at, $"\"{keyword}\" does not start a declaration. Expected needs, implements, param, input, output, provide, event, state, signal, drive, on, fun, test or shape.", "a declaration keyword", keyword);
            }

            i++;
        }

        return Bad(At(lines, start), $"Ember {name} is not closed with }}.", "}", string.Empty);
    }

    private static EmberResult Bad(Span at, string message, string expected, string found) => new(null, -1, new KindlingError(message, at, expected, found));

    private static void Flush(Ember ember, List<Comment> comments, string? declaration)
    {
        foreach (var c in comments)
        {
            ember.Comments.Add((declaration, c));
        }

        comments.Clear();
    }

    /// <summary>
    /// An arrow body has no braces. It is the statements after the arrow on this line, plus any
    /// following lines indented deeper than the handler, which are continuation lines such as an
    /// `else` branch. It ends at the first line at or shallower than the handler's indent.
    /// </summary>
    private static (string Body, int Next, BodySource Source) TakeArrowBody(string[] lines, int start, int handlerIndent)
    {
        var parts = new List<string>();
        var written = new List<string>();
        var first = lines[start];
        var arrow = first.IndexOf("->", StringComparison.Ordinal);
        var head = first[(arrow + 2)..].Trim();
        if (head.StartsWith('{'))
        {
            // A block after the arrow ends when its braces balance, like a function's.
            return TakeBracedBody(lines, start, first.IndexOf(head, StringComparison.Ordinal));
        }

        if (head.Length > 0)
        {
            parts.Add(head);
            written.Add(head);
        }

        var i = start + 1;
        while (i < lines.Length)
        {
            var raw = lines[i];
            if (raw.Trim().Length == 0)
            {
                break;
            }

            if (IndentOf(raw) <= handlerIndent)
            {
                break;
            }

            parts.Add(raw.Trim());
            written.Add(raw);
            i++;
        }

        var column = head.Length > 0 ? first.IndexOf(head, StringComparison.Ordinal) + 1 : arrow + 3;
        if (head.Length == 0)
        {
            // Nothing follows the arrow: the body is its continuation lines, which start one line lower.
            return (string.Join("\n", parts), i, new BodySource(start + 2, 1, string.Join("\n", written)));
        }

        return (string.Join("\n", parts), i, new BodySource(start + 1, column, string.Join("\n", written)));
    }

    /// <summary>A braced body ends when its braces balance. Lines are trimmed; the printer re-indents.</summary>
    private static (string Body, int Next, BodySource Source) TakeBracedBody(string[] lines, int start, int openColumn)
    {
        var parts = new List<string>();
        var written = new List<string>();
        var depth = 0;
        var seenOpen = false;
        var i = start;
        for (; i < lines.Length; i++)
        {
            var raw = i == start ? lines[i][openColumn..] : lines[i];
            var trimmed = raw.Trim();
            if (!seenOpen && trimmed.Length == 0)
            {
                continue;
            }

            foreach (var ch in trimmed)
            {
                if (ch == '{')
                {
                    depth++;
                    seenOpen = true;
                }
                else if (ch == '}')
                {
                    depth--;
                }
            }

            parts.Add(trimmed);
            written.Add(raw);
            if (seenOpen && depth == 0)
            {
                break;
            }
        }

        return (string.Join("\n", parts), i + 1, new BodySource(start + 1, openColumn + 1, string.Join("\n", written)));
    }

    private static IReadOnlyList<string> InsideBraces(string body)
    {
        var open = body.IndexOf('{');
        var close = body.LastIndexOf('}');
        if (open < 0 || close < open)
        {
            return [];
        }

        return body[(open + 1)..close].Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(static l => l.Length > 0).ToArray();
    }

    /// <summary>The parts of a list in a declaration, split at the commas outside every bracket, so `Dictionary(String, Int)` stays one part.</summary>
    private static IEnumerable<string> SplitList(string text)
    {
        var depth = 0;
        var start = 0;
        for (var i = 0; i <= text.Length; i++)
        {
            if (i == text.Length || (text[i] == ',' && depth == 0))
            {
                var part = text[start..i].Trim();
                if (part.Length > 0)
                {
                    yield return part;
                }

                start = i + 1;
            }
            else if (text[i] is '(' or '[')
            {
                depth++;
            }
            else if (text[i] is ')' or ']')
            {
                depth--;
            }
        }
    }

    private static string FirstWord(string text)
    {
        var space = text.IndexOf(' ');
        return space < 0 ? text : text[..space];
    }

    private static string AfterFirstWord(string text)
    {
        var space = text.IndexOf(' ');
        return space < 0 ? string.Empty : text[(space + 1)..].TrimStart();
    }

    private static int IndentOf(string line) => line.Length - line.TrimStart().Length;

    private static Span At(string[] lines, int index) => new(index + 1, IndentOf(lines[index]) + 1);

    /// <summary>The span of a piece of text on a declaration's line, or the declaration's own span when it is not found.</summary>
    private static Span Column(string line, string text, Span fallback)
    {
        var at = line.IndexOf(text, StringComparison.Ordinal);
        return at < 0 ? fallback : new Span(fallback.Line, at + 1);
    }

    private static Comment Comment(Span at, string text) => new(text, at);
}
