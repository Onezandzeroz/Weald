using System.Text;

namespace Hearth.Kindling;

/// <summary>
/// The canonical printer. The same model prints the same bytes every time: two-space indent, one
/// declaration per line, declarations in kind order, a blank line between kinds, bodies verbatim
/// but re-indented one level deeper than their declaration, comments on the line before what they
/// annotate, one final newline.
/// </summary>
public static class Printer
{
    /// <summary>The kinds in the order the specification fixes: needs, implements, param, input, output, event, state, signal, drive, on, fun, test, shape.</summary>
    private const int KindCount = 14;

    public static string Print(Pack pack)
    {
        var text = new StringBuilder();
        text.Append("pack ").Append(pack.Name).Append('\n');
        foreach (var ember in pack.Embers)
        {
            text.Append('\n');
            Print(text, ember);
        }

        return text.ToString();
    }

    public static string Print(Ember ember)
    {
        var text = new StringBuilder();
        Print(text, ember);
        return text.ToString();
    }

    private static void Print(StringBuilder text, Ember ember)
    {
        // A comment that precedes the Ember annotates the Ember.
        foreach (var (declaration, comment) in ember.Comments)
        {
            if (declaration is null)
            {
                text.Append(comment.Text).Append('\n');
            }
        }

        text.Append("ember ").Append(ember.Name).Append(" {\n");

        var sections = new List<string>[KindCount];
        for (var k = 0; k < KindCount; k++)
        {
            sections[k] = [];
        }

        if (ember.Needs.Count > 0)
        {
            sections[0].Add($"needs [{string.Join(", ", ember.Needs)}]");
        }

        if (ember.Implements.Count > 0)
        {
            sections[1].Add($"implements {string.Join(", ", ember.Implements)}");
        }

        foreach (var p in ember.Params)
        {
            sections[2].Add(Value("param", p));
        }

        foreach (var p in ember.Inputs)
        {
            sections[3].Add(Value("input", p));
        }

        foreach (var p in ember.Outputs)
        {
            sections[4].Add(Value("output", p));
        }

        foreach (var p in ember.Provides)
        {
            sections[5].Add(Value("provide", p));
        }

        foreach (var e in ember.Events)
        {
            sections[6].Add(e.Params.Count == 0 ? $"event {e.Name}" : $"event {e.Name}({string.Join(", ", e.Params)})");
        }

        foreach (var s in ember.States)
        {
            sections[7].Add(Value("state", s));
        }

        foreach (var s in ember.Signals)
        {
            sections[8].Add(Value("signal", s));
        }

        foreach (var d in ember.Drives)
        {
            sections[9].Add($"drive {d.Target} := {d.Expression}");
        }

        foreach (var h in ember.Handlers)
        {
            var head = h.Parameter is null ? h.Source : $"{h.Source}({h.Parameter})";
            if (h.Guard is not null)
            {
                head += $" when {h.Guard}";
            }

            sections[10].Add($"on {head} ->");
            foreach (var statement in h.Body.Split('\n'))
            {
                sections[10].Add("  " + statement.Trim());
            }
        }

        foreach (var f in ember.Functions)
        {
            // A function always shows its parameter list, empty or not, so a call site reads the same.
            var parameters = $"({string.Join(", ", f.Params)})";
            var lines = f.Body.Split('\n');
            sections[11].Add($"fun {f.Name}{parameters} {lines[0].Trim()}");
            foreach (var continuation in lines.Skip(1))
            {
                sections[11].Add("  " + continuation.Trim());
            }
        }

        foreach (var t in ember.Tests)
        {
            sections[12].Add($"test \"{t.Name}\" {{");
            foreach (var l in t.Lines)
            {
                sections[12].Add("  " + l);
            }

            sections[12].Add("}");
        }

        foreach (var s in ember.Shapes)
        {
            var parameters = s.Params.Count == 0 ? string.Empty : $"({string.Join(", ", s.Params)})";
            sections[13].Add($"shape{parameters} {{");
            foreach (var l in s.Lines)
            {
                sections[13].Add("  " + l);
            }

            sections[13].Add("}");
        }

        // Comments are keyed by the declaration they annotate, in source order.
        var notes = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var (declaration, comment) in ember.Comments)
        {
            if (declaration is null)
            {
                continue;
            }

            if (!notes.TryGetValue(declaration, out var list))
            {
                list = [];
                notes[declaration] = list;
            }

            list.Add(comment.Text);
        }

        var firstSection = true;
        for (var kind = 0; kind < KindCount; kind++)
        {
            var section = sections[kind];
            if (section.Count == 0)
            {
                continue;
            }

            if (!firstSection)
            {
                text.Append('\n');
            }

            firstSection = false;
            foreach (var line in section)
            {
                if (DeclarationName(kind, line) is { } name && notes.Remove(name, out var annotations))
                {
                    foreach (var annotation in annotations)
                    {
                        text.Append("  ").Append(annotation).Append('\n');
                    }
                }

                text.Append("  ").Append(line).Append('\n');
            }
        }

        text.Append("}\n");
    }

    private static string Value(string keyword, ProvideDecl p) => $"provide {p.Name}: {p.Type} = {p.Default}";

    private static string Value(string keyword, ValueDecl v)
    {
        var text = $"{keyword} {v.Name}: {v.Type}";
        var attributes = new List<string>();
        if (v.Sync is { } sync)
        {
            attributes.Add($"sync: {sync.ToString().ToLowerInvariant()}");
        }

        if (v.Budget is { } budget)
        {
            if (budget.MaxElements is { } max)
            {
                attributes.Add($"max: {max}");
            }

            if (budget.MaxBytes is { } bytes)
            {
                attributes.Add($"bytes: {bytes}");
            }
        }

        if (attributes.Count > 0)
        {
            text += $" ({string.Join(", ", attributes)})";
        }

        if (v.Default is not null)
        {
            text += $" = {v.Default}";
        }

        return text;
    }

    /// <summary>The name a printed declaration line declares, for attaching its comments. Null for kinds that declare no name.</summary>
    private static string? DeclarationName(int kind, string line)
    {
        var words = line.Split(' ');
        return kind switch
        {
            2 or 3 or 4 or 5 or 7 or 8 when words.Length > 1 => words[1].TrimEnd(':'),
            6 or 11 when words.Length > 1 => words[1].Split('(')[0],
            _ => null,
        };
    }
}
