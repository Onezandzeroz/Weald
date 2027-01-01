using System.Globalization;
using System.Text;

namespace Hearth.Kindling.Grammar;

public enum BinaryOp
{
    Add,
    Subtract,
    Multiply,
    Divide,
    Modulo,
    Equal,
    NotEqual,
    Less,
    Greater,
    LessEqual,
    GreaterEqual,
    And,
    Or,
}

public enum UnaryOp
{
    Negate,
    Not,
}

/// <summary>An expression as parsed: a tree with the span of every node.</summary>
public abstract record Expr(Span At);

/// <summary>A number as written. <see cref="Unit"/>, when present, makes it an angle or a duration.</summary>
public sealed record NumberExpr(double Value, bool IsInteger, string? Unit, string Text, Span At) : Expr(At);

public sealed record StringExpr(string Value, Span At) : Expr(At);

public sealed record ColorExpr(byte R, byte G, byte B, byte A, Span At) : Expr(At);

public sealed record BoolExpr(bool Value, Span At) : Expr(At);

public sealed record NoneExpr(Span At) : Expr(At);

/// <summary>A bare name: a param, input, state, signal or parameter of the same Ember.</summary>
public sealed record NameExpr(string Name, Span At) : Expr(At);

/// <summary>A capitalised name and a member: a sibling component's event or field, or a child entity's field.</summary>
public sealed record QualifiedExpr(string Type, string Member, Span At) : Expr(At);

/// <summary>A member of a value: a field of a reference, or a component of a vector.</summary>
public sealed record MemberExpr(Expr Target, string Name, Span At) : Expr(At);

/// <summary>A call. With no receiver it is a function, an event emission or a built-in; with one it is a member's call.</summary>
public sealed record CallExpr(string Name, Expr? Receiver, IReadOnlyList<Expr> Args, Span At) : Expr(At);

public sealed record UnaryExpr(UnaryOp Op, Expr Operand, Span At) : Expr(At);

public sealed record BinaryExpr(BinaryOp Op, Expr Left, Expr Right, Span At) : Expr(At);

public sealed record ConditionalExpr(Expr Condition, Expr Then, Expr Else, Span At) : Expr(At);

/// <summary>Reads a context value provided by an ancestor.</summary>
public sealed record UseExpr(string Name, Span At) : Expr(At);

/// <summary>A list literal, `[1, 2]`. Its kind, list or array, is the kind of the place it is written, and a list otherwise.</summary>
public sealed record ListExpr(IReadOnlyList<Expr> Items, Span At) : Expr(At);

/// <summary>A dictionary literal, `{"a": 1, "b": 2}`, keyed by strings. Bag literals do not exist: a bag's ids are minted as items are added.</summary>
public sealed record MapExpr(IReadOnlyList<(string Key, Expr Value)> Entries, Span At) : Expr(At);

/// <summary>A statement as parsed.</summary>
public abstract record Stmt(Span At);

/// <summary>Writes a state, an output, a local or the Ember's status. The target may name a property, which the checker refuses.</summary>
public sealed record WriteStmt(string Target, Expr Value, Span At) : Stmt(At);

public sealed record CallStmt(CallExpr Call, Span At) : Stmt(At);

public sealed record IfStmt(Expr Condition, Stmt Then, Stmt? Else, Span At) : Stmt(At);

public sealed record BlockStmt(IReadOnlyList<Stmt> Body, Span At) : Stmt(At);

public sealed record WhileStmt(Expr Condition, BlockStmt Body, Span At) : Stmt(At);

public sealed record ForEachStmt(string Variable, Expr Collection, BlockStmt Body, Span At) : Stmt(At);

public sealed record TryStmt(BlockStmt Body, string ErrorName, BlockStmt Recover, Span At) : Stmt(At);

public sealed record ReturnStmt(Expr? Value, Span At) : Stmt(At);

/// <summary>Declares a local of the body with its first value: <c>var total := 0</c>, or <c>var total: Int := 0</c> with its type written.</summary>
public sealed record VarStmt(string Name, string? Type, Expr Value, Span At) : Stmt(At);

public sealed record BreakStmt(Span At) : Stmt(At);

public sealed record ContinueStmt(Span At) : Stmt(At);

/// <summary>A line of a test: a <c>given</c>, a <c>when</c> or an <c>expect</c>.</summary>
public abstract record TestStep(Span At);

public sealed record GivenStep(IReadOnlyList<(string Name, Expr Value)> Values, Span At) : TestStep(At);

/// <summary>An event fired, a function called, or <c>advance(by)</c>.</summary>
public sealed record WhenStep(CallExpr Call, Span At) : TestStep(At);

/// <summary>Expressions that must hold, and events, written as calls, that must have been emitted.</summary>
public sealed record ExpectStep(IReadOnlyList<Expr> Values, Span At) : TestStep(At);

/// <summary>
/// The expression and statement parser. The structure parser keeps bodies verbatim for the printer; this one
/// reads them into trees for the checker. It never throws for bad input: a failure is a KindlingError
/// with the span of the fault.
/// </summary>
public static class Syntax
{
    /// <summary>Parses one expression, such as a default or a drive's value, from where it sits in the source.</summary>
    public static Result<Expr> ParseExpression(string text, Span at)
    {
        var tokens = Lexer.Over(text, at).Tokenize();
        if (tokens.IsError)
        {
            return Result<Expr>.Fail(tokens.Error!);
        }

        return new SyntaxParser(tokens.Value).ReadExpression();
    }

    /// <summary>Parses a braced body, which is a block.</summary>
    public static Result<Stmt> ParseBlock(BodySource source)
    {
        var tokens = Lexer.Over(source).Tokenize();
        if (tokens.IsError)
        {
            return Result<Stmt>.Fail(tokens.Error!);
        }

        return new SyntaxParser(tokens.Value).ReadBlock();
    }

    /// <summary>Parses an arrow body: statements one per line, with an `else` line continuing the `if` above it.</summary>
    public static Result<Stmt> ParseStatements(BodySource source)
    {
        var tokens = Lexer.Over(source).Tokenize();
        if (tokens.IsError)
        {
            return Result<Stmt>.Fail(tokens.Error!);
        }

        return new SyntaxParser(tokens.Value).ReadStatements();
    }

    /// <summary>Parses one line of a test from where it sits in the source.</summary>
    public static Result<TestStep> ParseTestStep(string text, Span at)
    {
        var tokens = Lexer.Over(text, at).Tokenize();
        if (tokens.IsError)
        {
            return Result<TestStep>.Fail(tokens.Error!);
        }

        return new SyntaxParser(tokens.Value).ReadTestStep();
    }

    /// <summary>Prints an expression in canonical form, with parentheses only where precedence needs them.</summary>
    public static string Print(Expr expr) => new Printer().Expression(expr, 0);

    /// <summary>Prints statements in canonical form, one per line, a block in braces.</summary>
    public static string Print(Stmt stmt)
    {
        var printer = new Printer();
        printer.Statement(stmt, 0);
        return printer.Text.ToString().TrimEnd('\n');
    }

    private sealed class Printer
    {
        private readonly StringBuilder _text = new();

        public StringBuilder Text => _text;

        public void Statement(Stmt stmt, int indent)
        {
            var pad = new string(' ', indent * 2);
            switch (stmt)
            {
                case WriteStmt write:
                    _text.Append(pad).Append(write.Target).Append(" := ").Append(Expression(write.Value, 0)).Append('\n');
                    break;
                case CallStmt call:
                    _text.Append(pad).Append(Expression(call.Call, 0)).Append('\n');
                    break;
                case IfStmt { Then: BlockStmt thenBlock } iff:
                    _text.Append(pad).Append("if ").Append(Expression(iff.Condition, 0)).Append(" {\n");
                    Statements(thenBlock.Body, indent + 1);
                    _text.Append(pad).Append('}');
                    ElseBlock(iff.Else, indent);
                    _text.Append('\n');
                    break;
                case IfStmt iff:
                    _text.Append(pad).Append("if ").Append(Expression(iff.Condition, 0)).Append(" then ");
                    Inline(iff.Then);
                    if (iff.Else is { } elseBranch)
                    {
                        _text.Append(" else ");
                        Inline(elseBranch);
                    }

                    _text.Append('\n');
                    break;
                case BlockStmt block:
                    _text.Append(pad).Append("{\n");
                    Statements(block.Body, indent + 1);
                    _text.Append(pad).Append("}\n");
                    break;
                case WhileStmt loop:
                    _text.Append(pad).Append("while ").Append(Expression(loop.Condition, 0)).Append(" {\n");
                    Statements(loop.Body.Body, indent + 1);
                    _text.Append(pad).Append("}\n");
                    break;
                case ForEachStmt each:
                    _text.Append(pad).Append("foreach ").Append(each.Variable).Append(" in ").Append(Expression(each.Collection, 0)).Append(" {\n");
                    Statements(each.Body.Body, indent + 1);
                    _text.Append(pad).Append("}\n");
                    break;
                case TryStmt guard:
                    _text.Append(pad).Append("try {\n");
                    Statements(guard.Body.Body, indent + 1);
                    _text.Append(pad).Append("} recover (").Append(guard.ErrorName).Append(") {\n");
                    Statements(guard.Recover.Body, indent + 1);
                    _text.Append(pad).Append("}\n");
                    break;
                case VarStmt declared:
                    _text.Append(pad).Append("var ").Append(declared.Name);
                    if (declared.Type is { } written)
                    {
                        _text.Append(": ").Append(written);
                    }

                    _text.Append(" := ").Append(Expression(declared.Value, 0)).Append('\n');
                    break;
                case ReturnStmt { Value: { } returned }:
                    _text.Append(pad).Append("return ").Append(Expression(returned, 0)).Append('\n');
                    break;
                case ReturnStmt:
                    _text.Append(pad).Append("return\n");
                    break;
                case BreakStmt:
                    _text.Append(pad).Append("break\n");
                    break;
                case ContinueStmt:
                    _text.Append(pad).Append("continue\n");
                    break;
                default:
                    throw new InvalidOperationException($"No printing for {stmt.GetType().Name}.");
            }
        }

        /// <summary>Prints one statement without the line break after it.</summary>
        private void Inline(Stmt stmt)
        {
            var nested = new Printer();
            nested.Statement(stmt, 0);
            _text.Append(nested._text.ToString().TrimEnd('\n'));
        }

        private void ElseBlock(Stmt? elseBranch, int indent)
        {
            if (elseBranch is null)
            {
                return;
            }

            _text.Append(" else ");
            if (elseBranch is BlockStmt block)
            {
                _text.Append("{\n");
                Statements(block.Body, indent + 1);
                _text.Append(new string(' ', indent * 2)).Append('}');
            }
            else
            {
                Inline(elseBranch);
            }
        }

        private void Statements(IReadOnlyList<Stmt> statements, int indent)
        {
            foreach (var stmt in statements)
            {
                Statement(stmt, indent);
            }
        }

        public string Expression(Expr expr, int parent)
        {
            var (text, precedence) = Form(expr);
            return precedence < parent ? $"({text})" : text;
        }

        private (string Text, int Precedence) Form(Expr expr)
        {
            switch (expr)
            {
                case NumberExpr number:
                    return (number.Text + (number.Unit is null ? string.Empty : " " + number.Unit), 9);
                case StringExpr s:
                    return ("\"" + s.Value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"", 9);
                case ColorExpr color:
                    return ("#" + color.R.ToString("x2", CultureInfo.InvariantCulture) + color.G.ToString("x2", CultureInfo.InvariantCulture)
                        + color.B.ToString("x2", CultureInfo.InvariantCulture) + color.A.ToString("x2", CultureInfo.InvariantCulture), 9);
                case BoolExpr b:
                    return (b.Value ? "true" : "false", 9);
                case NoneExpr:
                    return ("none", 9);
                case NameExpr name:
                    return (name.Name, 9);
                case QualifiedExpr qualified:
                    return (qualified.Type + "." + qualified.Member, 9);
                case MemberExpr member:
                    return (Expression(member.Target, 9) + "." + member.Name, 9);
                case CallExpr call:
                {
                    var head = call.Receiver is null ? call.Name : Expression(call.Receiver, 9) + "." + call.Name;
                    return (head + "(" + string.Join(", ", call.Args.Select(a => Expression(a, 0))) + ")", 9);
                }

                case UseExpr use:
                    return ("use " + use.Name, 9);
                case ListExpr list:
                    return ("[" + string.Join(", ", list.Items.Select(item => Expression(item, 0))) + "]", 9);
                case MapExpr map:
                    return ("{" + string.Join(", ", map.Entries.Select(entry => Quote(entry.Key) + ": " + Expression(entry.Value, 0))) + "}", 9);
                case UnaryExpr { Op: UnaryOp.Not } unary:
                    return ("not " + Expression(unary.Operand, 4), 3);
                case UnaryExpr unary:
                    return ("-" + Expression(unary.Operand, 9), 8);
                case BinaryExpr binary:
                {
                    // Left-associative: a right operand of the same precedence needs parentheses to keep the tree.
                    var precedence = Precedence(binary.Op);
                    return (Expression(binary.Left, precedence) + " " + Symbol(binary.Op) + " " + Expression(binary.Right, precedence + 1), precedence);
                }

                case ConditionalExpr conditional:
                    return (Expression(conditional.Condition, 1) + " ? " + Expression(conditional.Then, 0) + " : " + Expression(conditional.Else, 0), 0);
                default:
                    throw new InvalidOperationException($"No printing for {expr.GetType().Name}.");
            }
        }

        private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

        private static int Precedence(BinaryOp op) => op switch
        {
            BinaryOp.Or => 1,
            BinaryOp.And => 2,
            BinaryOp.Equal or BinaryOp.NotEqual or BinaryOp.Less or BinaryOp.Greater or BinaryOp.LessEqual or BinaryOp.GreaterEqual => 4,
            BinaryOp.Add or BinaryOp.Subtract => 5,
            _ => 6,
        };

        private static string Symbol(BinaryOp op) => op switch
        {
            BinaryOp.Add => "+",
            BinaryOp.Subtract => "-",
            BinaryOp.Multiply => "*",
            BinaryOp.Divide => "/",
            BinaryOp.Modulo => "%",
            BinaryOp.Equal => "==",
            BinaryOp.NotEqual => "!=",
            BinaryOp.Less => "<",
            BinaryOp.Greater => ">",
            BinaryOp.LessEqual => "<=",
            BinaryOp.GreaterEqual => ">=",
            BinaryOp.And => "and",
            _ => "or",
        };
    }
}
