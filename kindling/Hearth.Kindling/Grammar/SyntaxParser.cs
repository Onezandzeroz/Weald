using System.Globalization;

namespace Hearth.Kindling.Grammar;

/// <summary>Recursive descent over the lexer's tokens, for expressions, statements and test lines.</summary>
internal sealed class SyntaxParser
{
    private readonly Token[] _tokens;

    private int _index;

    public SyntaxParser(IReadOnlyList<Token> tokens) => _tokens = tokens as Token[] ?? tokens.ToArray();

    private Token Current => _tokens[Math.Min(_index, _tokens.Length - 1)];

    /// <summary>Parses one expression that fills the tokens.</summary>
    public Result<Expr> ReadExpression()
    {
        var expression = Expression();
        return expression.IsError ? expression : ToEnd(expression.Value);
    }

    /// <summary>Parses a block in braces that fills the tokens.</summary>
    public Result<Stmt> ReadBlock()
    {
        SkipNewlines();
        var block = Block();
        return block.IsError ? Result<Stmt>.Fail(block.Error!) : ToEnd<Stmt>(block.Value);
    }

    /// <summary>Parses statements that fill the tokens: an arrow body, one statement per line.</summary>
    public Result<Stmt> ReadStatements()
    {
        SkipNewlines();
        var statements = Statements(closeOnBrace: false);
        return statements.IsError ? Result<Stmt>.Fail(statements.Error!) : ToEnd<Stmt>(statements.Value);
    }

    public Result<TestStep> ReadTestStep()
    {
        var head = Current;
        if (head.Kind != TokenKind.Keyword || head.Text is not ("given" or "when" or "expect"))
        {
            return Result<TestStep>.Fail(Error("A test line starts with given, when or expect.", "given, when or expect"));
        }

        _index++;
        var step = head.Text switch
        {
            "given" => Given(),
            "when" => When(),
            _ => Expect(),
        };
        if (step.IsError)
        {
            return step;
        }

        SkipNewlines();
        return Current.Kind == TokenKind.End ? step : Result<TestStep>.Fail(Error("Text follows the end of the line.", "the end of the line"));
    }

    private Result<TestStep> Given()
    {
        var values = new List<(string Name, Expr Value)>();
        do
        {
            var name = Current;
            if (name.Kind != TokenKind.Identifier || char.IsUpper(name.Text[0]))
            {
                return Result<TestStep>.Fail(Error("A given names a param, an input or a state of the Ember, or a context value by its dotted name.", "a name"));
            }

            var target = DottedName();
            if (!TakeOp("="))
            {
                return Result<TestStep>.Fail(Error("A given is `name = expression`.", "="));
            }

            var value = Expression();
            if (value.IsError)
            {
                return Result<TestStep>.Fail(value.Error!);
            }

            values.Add((target, value.Value));
        }
        while (TakeOp(","));
        return new GivenStep(values, values[0].Value.At);
    }

    private Result<TestStep> When()
    {
        var call = Postfix();
        if (call.IsError)
        {
            return Result<TestStep>.Fail(call.Error!);
        }

        return call.Value is CallExpr callExpression
            ? new WhenStep(callExpression, callExpression.At)
            : Result<TestStep>.Fail(new KindlingError("A when is an event with its arguments, a function call, or advance(by).", call.Value.At, "a call", Syntax.Print(call.Value)));
    }

    private Result<TestStep> Expect()
    {
        var values = new List<Expr>();
        do
        {
            var value = Expression();
            if (value.IsError)
            {
                return Result<TestStep>.Fail(value.Error!);
            }

            values.Add(value.Value);
        }
        while (TakeOp(","));
        return new ExpectStep(values, values[0].At);
    }

    private Result<T> ToEnd<T>(T parsed)
    {
        SkipNewlines();
        return Current.Kind == TokenKind.End ? parsed : Result<T>.Fail(Error("Text follows what was parsed.", "the end"));
    }

    private void SkipNewlines()
    {
        while (Current.Kind == TokenKind.Newline)
        {
            _index++;
        }
    }

    private Result<BlockStmt> Block()
    {
        var open = Current;
        if (!TakeOp("{"))
        {
            return Result<BlockStmt>.Fail(Error("A block starts with {.", "{"));
        }

        var body = Statements(closeOnBrace: true);
        if (body.IsError)
        {
            return body;
        }

        if (!TakeOp("}"))
        {
            return Result<BlockStmt>.Fail(Error("A block ends with }.", "}"));
        }

        return new BlockStmt(body.Value.Body, open.At);
    }

    private Result<BlockStmt> Statements(bool closeOnBrace)
    {
        var statements = new List<Stmt>();
        SkipNewlines();
        while (Current.Kind != TokenKind.End && !(closeOnBrace && IsOp("}")))
        {
            var statement = Statement();
            if (statement.IsError)
            {
                return Result<BlockStmt>.Fail(statement.Error!);
            }

            statements.Add(statement.Value);
            if (Current.Kind == TokenKind.Newline)
            {
                SkipNewlines();
            }
            else if (TakeOp(";"))
            {
                SkipNewlines();
            }
            else if (Current.Kind != TokenKind.End && !(closeOnBrace && IsOp("}")))
            {
                return Result<BlockStmt>.Fail(Error("Statements are separated by a new line or ;.", "a new line or ;"));
            }
        }

        return new BlockStmt(statements, Current.At);
    }

    private Result<Stmt> Statement()
    {
        var head = Current;
        if (head.Kind == TokenKind.Keyword)
        {
            switch (head.Text)
            {
                case "if":
                    return If();
                case "while":
                {
                    _index++;
                    var condition = Expression();
                    if (condition.IsError)
                    {
                        return Result<Stmt>.Fail(condition.Error!);
                    }

                    var loopBody = Block();
                    return loopBody.IsError ? Result<Stmt>.Fail(loopBody.Error!) : new WhileStmt(condition.Value, (BlockStmt)loopBody.Value, head.At);
                }

                case "foreach":
                {
                    _index++;
                    var variable = Current;
                    if (variable.Kind != TokenKind.Identifier || char.IsUpper(variable.Text[0]))
                    {
                        return Result<Stmt>.Fail(Error("A foreach names its element.", "a name"));
                    }

                    _index++;
                    if (!TakeKeyword("in"))
                    {
                        return Result<Stmt>.Fail(Error("A foreach reads `foreach x in collection`.", "in"));
                    }

                    var collection = Expression();
                    if (collection.IsError)
                    {
                        return Result<Stmt>.Fail(collection.Error!);
                    }

                    var eachBody = Block();
                    return eachBody.IsError ? Result<Stmt>.Fail(eachBody.Error!) : new ForEachStmt(variable.Text, collection.Value, (BlockStmt)eachBody.Value, head.At);
                }

                case "try":
                {
                    _index++;
                    var body = Block();
                    if (body.IsError)
                    {
                        return Result<Stmt>.Fail(body.Error!);
                    }

                    // A `recover` may sit on the next line, as an `else` does. When nothing follows, the newlines stay unconsumed.
                    var afterBody = _index;
                    SkipNewlines();
                    if (!TakeKeyword("recover"))
                    {
                        _index = afterBody;
                        return Result<Stmt>.Fail(Error("A try ends with recover (e) { ... }.", "recover"));
                    }

                    if (!TakeOp("(") || Current.Kind != TokenKind.Identifier || char.IsUpper(Current.Text[0]))
                    {
                        return Result<Stmt>.Fail(Error("A recover names its error: recover (e).", "a name"));
                    }

                    var errorName = Current.Text;
                    _index++;
                    if (!TakeOp(")"))
                    {
                        return Result<Stmt>.Fail(Error("A recover's name ends with ).", ")"));
                    }

                    var recover = Block();
                    return recover.IsError ? Result<Stmt>.Fail(recover.Error!) : new TryStmt((BlockStmt)body.Value, errorName, (BlockStmt)recover.Value, head.At);
                }

                case "return":
                {
                    _index++;
                    if (!StartsExpression())
                    {
                        return new ReturnStmt(null, head.At);
                    }

                    var value = Expression();
                    return value.IsError ? Result<Stmt>.Fail(value.Error!) : new ReturnStmt(value.Value, head.At);
                }

                case "break":
                    _index++;
                    return new BreakStmt(head.At);
                case "continue":
                    _index++;
                    return new ContinueStmt(head.At);
                case "var":
                {
                    _index++;
                    if (Current.Kind != TokenKind.Identifier || char.IsUpper(Current.Text[0]))
                    {
                        return Result<Stmt>.Fail(Error("var names a local: var total := 0.", "a name"));
                    }

                    var name = Current.Text;
                    _index++;
                    string? type = null;
                    if (TakeOp(":"))
                    {
                        type = TypeName();
                        if (type is null)
                        {
                            return Result<Stmt>.Fail(Error("A local's type follows its colon: var total: Int := 0.", "a type"));
                        }
                    }

                    if (!TakeOp(":=") && !(type is not null && TakeOp("=")))
                    {
                        return Result<Stmt>.Fail(Error("A local is given its first value with :=.", ":="));
                    }

                    var first = Expression();
                    return first.IsError ? Result<Stmt>.Fail(first.Error!) : new VarStmt(name, type, first.Value, head.At);
                }
            }
        }

        if (IsOp("{"))
        {
            // Statements in their own braces, as a block in the middle of a body.
            var bare = Block();
            return bare.IsError ? Result<Stmt>.Fail(bare.Error!) : bare.Value;
        }

        if (head.Kind != TokenKind.Identifier)
        {
            return Result<Stmt>.Fail(Error("A statement writes with :=, calls, or starts with if, while, foreach, try, var, return, break or continue.", "a statement"));
        }

        var target = Postfix();
        if (target.IsError)
        {
            return Result<Stmt>.Fail(target.Error!);
        }

        if (TakeOp(":="))
        {
            var value = Expression();
            return value.IsError ? Result<Stmt>.Fail(value.Error!) : new WriteStmt(Path(target.Value), value.Value, head.At);
        }

        return target.Value is CallExpr call
            ? new CallStmt(call, head.At)
            : Result<Stmt>.Fail(Error($"\"{Path(target.Value)}\" stands alone: write it with := or call it with ( ).", ":= or ("));
    }

    /// <summary>The dotted name after <c>use</c>, as <c>outfit.accent</c>. The first identifier is current.</summary>
    private string DottedName()
    {
        var text = Take().Text;
        while (IsOp(".") && _tokens[Math.Min(_index + 1, _tokens.Length - 1)].Kind == TokenKind.Identifier)
        {
            _index++;
            text += "." + Take().Text;
        }

        return text;
    }

    /// <summary>A type name as written: <c>Int</c>, or <c>Hearth.Color</c>. Null when the next tokens are not one.</summary>
    private string? TypeName()
    {
        if (Current.Kind != TokenKind.Identifier)
        {
            return null;
        }

        var text = Current.Text;
        _index++;
        while (IsOp(".") && _tokens[_index + 1].Kind == TokenKind.Identifier)
        {
            _index++;
            text += "." + Current.Text;
            _index++;
        }

        return text;
    }

    private static string Path(Expr expr) => expr switch
    {
        NameExpr name => name.Name,
        QualifiedExpr qualified => qualified.Type + "." + qualified.Member,
        MemberExpr member => Path(member.Target) + "." + member.Name,
        _ => Syntax.Print(expr),
    };

    private Result<Stmt> If()
    {
        var head = Current;
        _index++;
        var condition = Expression();
        if (condition.IsError)
        {
            return Result<Stmt>.Fail(condition.Error!);
        }

        Result<Stmt> then;
        if (TakeOp("{"))
        {
            var body = Statements(closeOnBrace: true);
            if (body.IsError)
            {
                return Result<Stmt>.Fail(body.Error!);
            }

            if (!TakeOp("}"))
            {
                return Result<Stmt>.Fail(Error("A block ends with }.", "}"));
            }

            then = new BlockStmt(body.Value.Body, head.At);
        }
        else if (TakeKeyword("then"))
        {
            then = Statement();
            if (then.IsError)
            {
                return then;
            }
        }
        else
        {
            return Result<Stmt>.Fail(Error("An if continues with then, or with a block in braces.", "then or {"));
        }

        // An `else` may sit on the next line, as an arrow body's continuation line does. When nothing
        // follows, the newlines stay unconsumed so the statement list sees its separator.
        var afterThen = _index;
        SkipNewlines();
        if (!TakeKeyword("else"))
        {
            _index = afterThen;
            return new IfStmt(condition.Value, then.Value, null, head.At);
        }

        var elseBranch = Current is { Kind: TokenKind.Keyword, Text: "if" } ? Statement() : AsStatement(Block());
        return elseBranch.IsError ? Result<Stmt>.Fail(elseBranch.Error!) : new IfStmt(condition.Value, then.Value, elseBranch.Value, head.At);
    }

    private static Result<Stmt> AsStatement(Result<BlockStmt> block) => block.IsError ? Result<Stmt>.Fail(block.Error!) : block.Value;

    private bool StartsExpression() =>
        Current.Kind is TokenKind.Number or TokenKind.String or TokenKind.Color or TokenKind.Identifier
        || (Current.Kind == TokenKind.Keyword && Current.Text is "true" or "false" or "none" or "not" or "use")
        || IsOp("(") || IsOp("-") || IsOp("!");

    public Result<Expr> Expression() => Conditional();

    private Result<Expr> Conditional()
    {
        var condition = Or();
        if (condition.IsError || !TakeOp("?"))
        {
            return condition;
        }

        var then = Conditional();
        if (then.IsError)
        {
            return then;
        }

        if (!TakeOp(":"))
        {
            return Result<Expr>.Fail(Error("A conditional is `c ? a : b`.", ":"));
        }

        var otherwise = Conditional();
        return otherwise.IsError ? Result<Expr>.Fail(otherwise.Error!) : new ConditionalExpr(condition.Value, then.Value, otherwise.Value, condition.Value.At);
    }

    private Result<Expr> Or()
    {
        var left = And();
        while (left.IsOk && TakeKeyword("or"))
        {
            var right = And();
            left = right.IsError ? right : new BinaryExpr(BinaryOp.Or, left.Value, right.Value, left.Value.At);
        }

        return left;
    }

    private Result<Expr> And()
    {
        var left = Not();
        while (left.IsOk && TakeKeyword("and"))
        {
            var right = Not();
            left = right.IsError ? right : new BinaryExpr(BinaryOp.And, left.Value, right.Value, left.Value.At);
        }

        return left;
    }

    private Result<Expr> Not()
    {
        var op = Current;
        if (!TakeKeyword("not") && !TakeOp("!"))
        {
            return Comparison();
        }

        var operand = Not();
        return operand.IsError ? operand : new UnaryExpr(UnaryOp.Not, operand.Value, op.At);
    }

    private Result<Expr> Comparison()
    {
        var left = Sum();
        if (left.IsError || Current.Kind != TokenKind.Operator || Current.Text is not ("==" or "!=" or "<" or ">" or "<=" or ">="))
        {
            return left;
        }

        var op = Current.Text switch
        {
            "==" => BinaryOp.Equal,
            "!=" => BinaryOp.NotEqual,
            "<" => BinaryOp.Less,
            ">" => BinaryOp.Greater,
            "<=" => BinaryOp.LessEqual,
            _ => BinaryOp.GreaterEqual,
        };
        _index++;
        var right = Sum();
        return right.IsError ? right : new BinaryExpr(op, left.Value, right.Value, left.Value.At);
    }

    private Result<Expr> Sum()
    {
        var left = Product();
        while (left.IsOk && Current is { Kind: TokenKind.Operator, Text: "+" or "-" })
        {
            var op = Take().Text == "+" ? BinaryOp.Add : BinaryOp.Subtract;
            var right = Product();
            left = right.IsError ? right : new BinaryExpr(op, left.Value, right.Value, left.Value.At);
        }

        return left;
    }

    private Result<Expr> Product()
    {
        var left = Unary();
        while (left.IsOk && Current is { Kind: TokenKind.Operator, Text: "*" or "/" or "%" })
        {
            var op = Take().Text switch
            {
                "*" => BinaryOp.Multiply,
                "/" => BinaryOp.Divide,
                _ => BinaryOp.Modulo,
            };
            var right = Unary();
            left = right.IsError ? right : new BinaryExpr(op, left.Value, right.Value, left.Value.At);
        }

        return left;
    }

    private Result<Expr> Unary()
    {
        var op = Current;
        if (!TakeOp("-"))
        {
            return Postfix();
        }

        var operand = Unary();
        return operand.IsError ? operand : new UnaryExpr(UnaryOp.Negate, operand.Value, op.At);
    }

    private Result<Expr> Postfix()
    {
        var current = Primary();
        while (current.IsOk)
        {
            // Every postfix form keeps the span of what it starts from, so a whole access spans from its first token.
            var at = current.Value.At;
            if (TakeOp("."))
            {
                var member = Current;
                if (member.Kind != TokenKind.Identifier)
                {
                    return Result<Expr>.Fail(Error("A member access names its member.", "a name"));
                }

                _index++;
                current = new MemberExpr(current.Value, member.Text, at);
                continue;
            }

            if (!IsOp("("))
            {
                break;
            }

            var args = Arguments();
            if (args.IsError)
            {
                return Result<Expr>.Fail(args.Error!);
            }

            current = current.Value switch
            {
                NameExpr name => new CallExpr(name.Name, null, args.Value, at),
                QualifiedExpr qualified => new CallExpr(qualified.Member, new NameExpr(qualified.Type, qualified.At), args.Value, at),
                MemberExpr member => new CallExpr(member.Name, member.Target, args.Value, at),
                _ => Result<Expr>.Fail(new KindlingError("Only a name is called.", at, "a function, an event or a member", Syntax.Print(current.Value))),
            };
        }

        return current;
    }

    private Result<Expr> Primary()
    {
        var token = Current;
        switch (token.Kind)
        {
            case TokenKind.Number:
            {
                _index++;
                var isInteger = !token.Text.Contains('.', StringComparison.Ordinal) && !token.Text.Contains('e', StringComparison.OrdinalIgnoreCase);
                return new NumberExpr(double.Parse(token.Text, CultureInfo.InvariantCulture), isInteger, token.Unit, token.Text, token.At);
            }

            case TokenKind.String:
                _index++;
                return new StringExpr(token.Text, token.At);
            case TokenKind.Color:
            {
                _index++;
                var r = byte.Parse(token.Text[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                var g = byte.Parse(token.Text[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                var b = byte.Parse(token.Text[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                var a = token.Text.Length == 8 ? byte.Parse(token.Text[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture) : (byte)255;
                return new ColorExpr(r, g, b, a, token.At);
            }

            case TokenKind.Keyword:
                _index++;
                return token.Text switch
                {
                    "true" => new BoolExpr(true, token.At),
                    "false" => new BoolExpr(false, token.At),
                    "none" => new NoneExpr(token.At),
                    "use" when Current.Kind == TokenKind.Identifier => new UseExpr(DottedName(), token.At),
                    "use" => Result<Expr>.Fail(new KindlingError("`use` names the context value it reads.", token.At, "a name", token.Text)),
                    _ => Result<Expr>.Fail(new KindlingError($"\"{token.Text}\" does not start an expression.", token.At, "an expression", token.Text)),
                };
            case TokenKind.Identifier when char.IsUpper(token.Text[0]):
            {
                _index++;
                if (!TakeOp(".") || Current.Kind != TokenKind.Identifier)
                {
                    return Result<Expr>.Fail(new KindlingError($"A capitalised name names something outside the Ember, as {token.Text}.member.", token.At, "a member after the dot", token.Text));
                }

                var member = Take();
                return new QualifiedExpr(token.Text, member.Text, token.At);
            }

            case TokenKind.Identifier:
                _index++;
                return new NameExpr(token.Text, token.At);
            case TokenKind.Operator when token.Text == "[":
            {
                _index++;
                var items = new List<Expr>();
                if (!TakeOp("]"))
                {
                    do
                    {
                        var item = Expression();
                        if (item.IsError)
                        {
                            return item;
                        }

                        items.Add(item.Value);
                    }
                    while (TakeOp(","));
                    if (!TakeOp("]"))
                    {
                        return Result<Expr>.Fail(Error("A list literal ends with ].", "]"));
                    }
                }

                return new ListExpr(items, token.At);
            }

            case TokenKind.Operator when token.Text == "{":
            {
                _index++;
                var entries = new List<(string Key, Expr Value)>();
                if (!TakeOp("}"))
                {
                    do
                    {
                        var key = Current;
                        if (key.Kind != TokenKind.String)
                        {
                            return Result<Expr>.Fail(Error("A dictionary literal keys each value with a string.", "a string key"));
                        }

                        _index++;
                        if (!TakeOp(":"))
                        {
                            return Result<Expr>.Fail(Error("A dictionary literal writes its key and value as \"key\": value.", ":"));
                        }

                        var value = Expression();
                        if (value.IsError)
                        {
                            return value;
                        }

                        entries.Add((key.Text, value.Value));
                    }
                    while (TakeOp(","));
                    if (!TakeOp("}"))
                    {
                        return Result<Expr>.Fail(Error("A dictionary literal ends with }.", "}"));
                    }
                }

                return new MapExpr(entries, token.At);
            }

            case TokenKind.Operator when token.Text == "(":
            {
                _index++;
                var inner = Expression();
                if (inner.IsError)
                {
                    return inner;
                }

                // A bracketed expression spans from its opening bracket, which the printer puts back.
                return TakeOp(")") ? inner.Value with { At = token.At } : Result<Expr>.Fail(Error("A bracketed expression ends with ).", ")"));
            }

            default:
                return Result<Expr>.Fail(new KindlingError($"\"{Describe(token)}\" does not start an expression.", token.At, "an expression", Describe(token)));
        }
    }

    private Result<List<Expr>> Arguments()
    {
        if (!TakeOp("("))
        {
            return Result<List<Expr>>.Fail(Error("A call's arguments are in ( ).", "("));
        }

        if (TakeOp(")"))
        {
            return Result<List<Expr>>.Ok([]);
        }

        var args = new List<Expr>();
        do
        {
            var argument = Expression();
            if (argument.IsError)
            {
                return Result<List<Expr>>.Fail(argument.Error!);
            }

            args.Add(argument.Value);
        }
        while (TakeOp(","));
        return TakeOp(")") ? args : Result<List<Expr>>.Fail(Error("A call's arguments end with ).", ")"));
    }

    private KindlingError Error(string message, string expected) => new(message, Current.At, expected, Describe(Current));

    private static string Describe(Token token) => token.Kind switch
    {
        TokenKind.End => "the end",
        TokenKind.Newline => "the end of the line",
        _ => token.Text,
    };

    private Token Take()
    {
        var token = Current;
        _index++;
        return token;
    }

    private bool IsOp(string text) => Current.Kind == TokenKind.Operator && Current.Text == text;

    private bool TakeOp(string text)
    {
        if (!IsOp(text))
        {
            return false;
        }

        _index++;
        return true;
    }

    private bool TakeKeyword(string text)
    {
        if (Current.Kind != TokenKind.Keyword || Current.Text != text)
        {
            return false;
        }

        _index++;
        return true;
    }
}
