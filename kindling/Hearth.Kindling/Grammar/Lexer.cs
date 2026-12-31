using System.Text;

namespace Hearth.Kindling.Grammar;

public enum TokenKind
{
    /// <summary>A name in either case: lowerCamel for values, UpperCamel for types and entities.</summary>
    Identifier,

    Number,

    String,

    Color,

    Keyword,

    /// <summary>An operator or a punctuation mark: <c>:=</c>, <c>+</c>, <c>(</c>, <c>{</c> and so on.</summary>
    Operator,

    Newline,

    End,
}

/// <summary>One lexed token, with the line and column it starts at.</summary>
public readonly record struct Token(TokenKind Kind, string Text, Span At)
{
    /// <summary>For a number with a unit: <c>deg</c>, <c>rad</c>, <c>s</c> or <c>ms</c>.</summary>
    public string? Unit { get; init; }
}

/// <summary>
/// The lexer for expressions and bodies. It reads the lines of a body as written, so every token carries the
/// line and column the author sees. A newline ends a statement, except inside parentheses and brackets,
/// where it is white space. It never throws for bad input.
/// </summary>
public sealed class Lexer
{
    private static readonly HashSet<string> Units = new(StringComparer.Ordinal) { "deg", "rad", "s", "ms" };

    private static readonly string[] LongOperators = [":=", "->", "==", "!=", "<=", ">="];

    private static readonly string[] ShortOperators = ["+", "-", "*", "/", "%", "<", ">", "!", "?", ":", ".", ",", ";", "(", ")", "{", "}", "[", "]", "="];

    private readonly string[] _lines;

    private readonly int _firstLine;

    private readonly int _firstColumn;

    private readonly List<Token> _tokens = [];

    private int _depth;

    private Lexer(string[] lines, int firstLine, int firstColumn)
    {
        _lines = lines;
        _firstLine = firstLine;
        _firstColumn = firstColumn;
    }

    /// <summary>Lexes a body where it sits in the source.</summary>
    public static Lexer Over(BodySource source) => new(source.Text.Split('\n'), source.FirstLine, source.FirstColumn);

    /// <summary>Lexes one piece of text as if it began at a span, such as a default on its declaration's line.</summary>
    public static Lexer Over(string text, Span at) => new(text.Split('\n'), at.Line, at.Column);

    public Result<IReadOnlyList<Token>> Tokenize()
    {
        for (var k = 0; k < _lines.Length; k++)
        {
            var line = _lines[k];

            // The first line begins at the start column; the rest are whole lines.
            var offset = k == 0 ? _firstColumn - 1 : 0;
            var i = 0;
            while (i < line.Length)
            {
                var ch = line[i];
                if (ch is ' ' or '\t')
                {
                    i++;
                    continue;
                }

                if (ch == '/' && i + 1 < line.Length && line[i + 1] == '/')
                {
                    break;
                }

                var at = new Span(_firstLine + k, offset + i + 1);
                if (char.IsAsciiDigit(ch))
                {
                    var (token, next) = Number(line, i, at);
                    if (token is null)
                    {
                        return Result<IReadOnlyList<Token>>.Fail(new KindlingError($"Unexpected text after the number: \"{line[next..].Trim()}\".", at, "a number", line[i..next].Trim()));
                    }

                    _tokens.Add(token.Value);
                    i = next;
                    continue;
                }

                if (ch == '"')
                {
                    var (text, next) = StringLiteral(line, i);
                    if (text is null)
                    {
                        return Result<IReadOnlyList<Token>>.Fail(new KindlingError("A string is not closed on its line.", at, "a closing quote", line[i..]));
                    }

                    _tokens.Add(new Token(TokenKind.String, text, at));
                    i = next;
                    continue;
                }

                if (ch == '#')
                {
                    var j = i + 1;
                    while (j < line.Length && char.IsAsciiHexDigit(line[j]))
                    {
                        j++;
                    }

                    var digits = j - i - 1;
                    if (digits is not (6 or 8))
                    {
                        return Result<IReadOnlyList<Token>>.Fail(new KindlingError("A colour is #rrggbb or #rrggbbaa.", at, "#rrggbb", line[i..j]));
                    }

                    _tokens.Add(new Token(TokenKind.Color, line[(i + 1)..j], at));
                    i = j;
                    continue;
                }

                if (char.IsAsciiLetter(ch) || ch == '_')
                {
                    var j = i + 1;
                    while (j < line.Length && (char.IsAsciiLetterOrDigit(line[j]) || line[j] == '_'))
                    {
                        j++;
                    }

                    var word = line[i..j];
                    _tokens.Add(new Token(Keywords.Reserved.Contains(word) ? TokenKind.Keyword : TokenKind.Identifier, word, at));
                    i = j;
                    continue;
                }

                var op = LongOperators.FirstOrDefault(o => line.AsSpan(i).StartsWith(o, StringComparison.Ordinal))
                    ?? ShortOperators.FirstOrDefault(o => line[i] == o[0]);
                if (op is null)
                {
                    return Result<IReadOnlyList<Token>>.Fail(new KindlingError($"\"{ch}\" does not start anything here.", at, "an expression", ch.ToString()));
                }

                if (op is "(" or "[")
                {
                    _depth++;
                }
                else if (op is ")" or "]" && _depth > 0)
                {
                    _depth--;
                }

                _tokens.Add(new Token(TokenKind.Operator, op, at));
                i += op.Length;
            }

            if (_depth == 0 && _tokens.Count > 0 && _tokens[^1].Kind != TokenKind.Newline)
            {
                _tokens.Add(new Token(TokenKind.Newline, "\n", new Span(_firstLine + k, offset + line.Length + 1)));
            }
        }

        // The end token sits where the text ends, so a fault there points just past the last thing read.
        var end = _tokens.Count > 0
            ? (_tokens[^1].Kind == TokenKind.Newline ? _tokens[^1].At : new Span(_tokens[^1].At.Line, _tokens[^1].At.Column + _tokens[^1].Text.Length))
            : new Span(_firstLine, _firstColumn);
        while (_tokens.Count > 0 && _tokens[^1].Kind == TokenKind.Newline)
        {
            _tokens.RemoveAt(_tokens.Count - 1);
        }

        _tokens.Add(new Token(TokenKind.End, string.Empty, end));
        return Result<IReadOnlyList<Token>>.Ok(_tokens.ToArray());
    }

    /// <summary>Reads a number and its unit. Returns null when text that is not a unit follows the digits.</summary>
    private (Token? Token, int Next) Number(string line, int i, Span at)
    {
        var j = i;
        while (j < line.Length && char.IsAsciiDigit(line[j]))
        {
            j++;
        }

        if (j + 1 < line.Length && line[j] == '.' && char.IsAsciiDigit(line[j + 1]))
        {
            j++;
            while (j < line.Length && char.IsAsciiDigit(line[j]))
            {
                j++;
            }
        }

        if (j < line.Length && line[j] is 'e' or 'E')
        {
            var k = j + 1;
            if (k < line.Length && line[k] is '+' or '-')
            {
                k++;
            }

            if (k < line.Length && char.IsAsciiDigit(line[k]))
            {
                j = k;
                while (j < line.Length && char.IsAsciiDigit(line[j]))
                {
                    j++;
                }
            }
        }

        var text = line[i..j];
        var value = double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        var unitAt = j;
        while (unitAt < line.Length && line[unitAt] is ' ' or '\t')
        {
            unitAt++;
        }

        string? unit = null;
        if (unitAt < line.Length && (char.IsAsciiLetter(line[unitAt]) || line[unitAt] == '_'))
        {
            var end = unitAt + 1;
            while (end < line.Length && (char.IsAsciiLetterOrDigit(line[end]) || line[end] == '_'))
            {
                end++;
            }

            var word = line[unitAt..end];
            if (!Units.Contains(word))
            {
                // A keyword after a space is the next token, as the `then` of `if n <= 0 then`. Any other word is a unit that does not exist.
                if (unitAt > j && Keywords.Reserved.Contains(word))
                {
                    return (new Token(TokenKind.Number, text, at), j);
                }

                return (null, j);
            }

            unit = word;
            j = end;
        }

        return (new Token(TokenKind.Number, text, at) { Unit = unit }, j);
    }

    private static (string? Text, int Next) StringLiteral(string line, int i)
    {
        var text = new StringBuilder();
        var j = i + 1;
        while (j < line.Length)
        {
            var ch = line[j];
            if (ch == '"')
            {
                return (text.ToString(), j + 1);
            }

            if (ch == '\\' && j + 1 < line.Length)
            {
                text.Append(line[j + 1] switch
                {
                    'n' => '\n',
                    't' => '\t',
                    _ => line[j + 1],
                });
                j += 2;
                continue;
            }

            text.Append(ch);
            j++;
        }

        return (null, j);
    }
}
