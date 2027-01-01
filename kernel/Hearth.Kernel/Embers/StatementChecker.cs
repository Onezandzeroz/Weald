using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Kindling;
using Hearth.Kindling.Grammar;

namespace Hearth.Kernel.Embers;

/// <summary>
/// Checks the statements of a function or a handler against the Ember's variables, its own events
/// and functions, and the locals of the body. Writes land on a state, an output, status or a local;
/// a call runs a built-in or a function, or emits one of the Ember's events.
/// </summary>
public sealed class StatementChecker
{
    private readonly IReadOnlyDictionary<string, Variable> _variables;

    private readonly CheckScope _scope;

    private readonly ExpressionChecker _expressions;

    private readonly FunctionSignature? _function;

    private readonly List<TExpr> _returns = [];

    public StatementChecker(IEnumerable<Variable> variables, CheckScope scope, ExpressionChecker expressions, FunctionSignature? function)
    {
        _variables = variables.ToDictionary(static v => v.Name, StringComparer.Ordinal);
        _scope = scope;
        _expressions = expressions;
        _function = function;
    }

    /// <summary>The typed values that return statements gave, each with a type the checker knows.</summary>
    public IReadOnlyList<TExpr> Returns => _returns;

    /// <summary>True when the body returns without a value, which a function must do everywhere or nowhere.</summary>
    public bool ReturnsNothing { get; private set; }

    public Result<IReadOnlyList<TStmt>> Check(IReadOnlyList<Stmt> body) => Block(body, insideLoop: false);

    /// <summary>
    /// `foreach x in c { ... }` runs as a while loop over three locals of the body: the collection,
    /// its count and a position. Each pass reads the item at the position, steps past it, and then
    /// runs the body, so a continue steps too. The hidden names cannot be written, as identifiers
    /// start with a letter. A dictionary or a bag yields its keys, in key order.
    /// </summary>
    private Result<TStmt> Each(ForEachStmt each, SourceSpan at)
    {
        var collection = _expressions.Check(each.Collection);
        if (collection.IsError)
        {
            return Result<TStmt>.Fail(collection.Error!);
        }

        var type = collection.Value.Type;
        if (!type.IsCollection || type.Element is null)
        {
            return Result<TStmt>.Fail(Fail($"A foreach reads a collection with an element type, and this is a {TypeCatalog.NameOf(type)}.", each.Collection.At, "a collection", TypeCatalog.NameOf(type)));
        }

        var itemType = type.Kind is FieldKind.Map or FieldKind.Bag ? FieldType.String : type.Element;
        var source = _scope.Declare($"__each{_scope.Count}", type, at);
        var count = _scope.Declare($"__count{_scope.Count}", FieldType.Int, at);
        var position = _scope.Declare($"__position{_scope.Count}", FieldType.Int, at);
        var item = _scope.Declare(each.Variable, itemType, at);
        foreach (var declared in new[] { source, count, position, item })
        {
            if (declared.IsError)
            {
                return Result<TStmt>.Fail(declared.Error!);
            }
        }

        var body = Block(each.Body.Body, insideLoop: true);
        if (body.IsError)
        {
            return Result<TStmt>.Fail(body.Error!);
        }

        TExpr Read(Local local) => new TLocal(local, local.Type!, at);
        TStmt Put(Local local, TExpr value) => new TWrite(new WriteTarget(null, local.Index, local.Type!), value, at);
        var loop = new TWhile(
            new TBinary(BinaryOp.Less, Read(position.Value), Read(count.Value), FieldType.Bool, at),
            [
                Put(item.Value, new TCall(BuiltIn.Pick, [Read(source.Value), Read(position.Value)], itemType, at)),
                Put(position.Value, new TBinary(BinaryOp.Add, Read(position.Value), new TConst(new IntValue(1), FieldType.Int, at), FieldType.Int, at)),
                .. body.Value,
            ],
            at);
        return new TBlock(
        [
            Put(source.Value, collection.Value),
            Put(count.Value, new TCall(BuiltIn.Count, [Read(source.Value)], FieldType.Int, at)),
            Put(position.Value, new TConst(new IntValue(0), FieldType.Int, at)),
            loop,
        ], at);
    }

    private Result<IReadOnlyList<TStmt>> Block(IReadOnlyList<Stmt> statements, bool insideLoop)
    {
        var typed = new List<TStmt>();
        foreach (var statement in statements)
        {
            var one = Statement(statement, insideLoop);
            if (one.IsError)
            {
                return Result<IReadOnlyList<TStmt>>.Fail(one.Error!);
            }

            typed.Add(one.Value);
        }

        return typed;
    }

    /// <summary>The statements of a branch: a block's own, or the one statement on its own.</summary>
    private static IReadOnlyList<Stmt> Branch(Stmt statement) => statement is BlockStmt block ? block.Body : [statement];

    /// <summary>Null when a condition is a Bool, or is not yet known while types are being found.</summary>
    private static HearthError? Bool(TExpr condition, Span at, bool inferring) =>
        condition.Type == FieldType.Bool || (inferring && condition.Type == TypeCatalog.Unknown)
            ? null
            : Fail($"A condition is a Bool, and this is a {TypeCatalog.NameOf(condition.Type)}.", at, "a Bool", TypeCatalog.NameOf(condition.Type));

    private Result<TStmt> Statement(Stmt statement, bool insideLoop)
    {
        var at = Source.Of(statement.At);
        switch (statement)
        {
            case WriteStmt write:
            {
                if (write.Target.Contains('.', StringComparison.Ordinal))
                {
                    return Result<TStmt>.Fail(Fail($"{write.Target} is a property. Only a drive writes a property.", statement.At, "a state, an output, status or a local", write.Target));
                }

                WriteTarget destination;
                if (_variables.TryGetValue(write.Target, out var variable))
                {
                    if (variable.Kind is not (ValueKind.State or ValueKind.Output))
                    {
                        var what = variable.Kind switch
                        {
                            ValueKind.Param => "a param, which is set per instance",
                            ValueKind.Input => "an input, which the parent binds",
                            _ => "a signal, which is derived",
                        };
                        return Result<TStmt>.Fail(Fail($"{write.Target} is {what}. A function or a handler writes a state, an output, status or a local.", statement.At, "a state, an output, status or a local", write.Target));
                    }

                    destination = new WriteTarget(variable, null, variable.Type);
                }
                else if (_scope.Local(write.Target) is { } local)
                {
                    destination = new WriteTarget(null, local.Index, local.Type ?? TypeCatalog.Unknown);
                }
                else
                {
                    return Result<TStmt>.Fail(Fail($"\"{write.Target}\" is not declared in this Ember.", statement.At, "a state, an output, status or a local", write.Target));
                }

                var value = _expressions.Check(write.Value);
                if (value.IsError)
                {
                    return Result<TStmt>.Fail(value.Error!);
                }

                if (destination.Type == TypeCatalog.Unknown)
                {
                    // A parameter written before it is read takes the type of what is written to it.
                    if (value.Value.Type == TypeCatalog.Unknown)
                    {
                        return _scope.Inferring
                            ? new TWrite(destination, value.Value, at)
                            : Result<TStmt>.Fail(Fail($"The type of \"{write.Target}\" cannot be inferred from its use.", statement.At, "a typed value", TypeCatalog.NameOf(TypeCatalog.Unknown)));
                    }

                    var target = _scope.Local(write.Target)!;
                    target.Type = value.Value.Type;
                    target.BoundAt = at;
                    return new TWrite(destination with { Type = value.Value.Type }, value.Value, at);
                }

                var checkedValue = _expressions.CheckAs(write.Value, destination.Type);
                return checkedValue.IsError ? Result<TStmt>.Fail(checkedValue.Error!) : new TWrite(destination, checkedValue.Value, at);
            }

            case VarStmt declared:
            {
                FieldType? written = null;
                if (declared.Type is not null)
                {
                    if (!TypeCatalog.TryParse(declared.Type, out var parsed))
                    {
                        return Result<TStmt>.Fail(Fail($"\"{declared.Name}\" is declared as \"{declared.Type}\", which is not a type of the catalogue.", statement.At, "a type of the catalogue", declared.Type));
                    }

                    written = parsed;
                }

                // The value is checked before the local exists, so it cannot read the name it declares.
                var first = written is { } typed ? _expressions.CheckAs(declared.Value, typed) : _expressions.Check(declared.Value);
                if (first.IsError)
                {
                    return Result<TStmt>.Fail(first.Error!);
                }

                var local = _scope.Declare(declared.Name, written ?? (first.Value.Type == TypeCatalog.Unknown ? null : first.Value.Type), at);
                if (local.IsError)
                {
                    return Result<TStmt>.Fail(local.Error!);
                }

                return new TWrite(new WriteTarget(null, local.Value.Index, written ?? first.Value.Type), first.Value, at);
            }

            case CallStmt { Call: CallExpr { Receiver: null } call } when _scope.Events.TryGetValue(call.Name, out var emitted):
            {
                if (call.Args.Count != emitted.Parameters.Count)
                {
                    return Result<TStmt>.Fail(Fail($"The event {call.Name} takes {emitted.Parameters.Count} argument(s), not {call.Args.Count}.", statement.At, $"{emitted.Parameters.Count} argument(s)", call.Args.Count.ToString()));
                }

                var arguments = new List<TExpr>();
                for (var i = 0; i < call.Args.Count; i++)
                {
                    var argument = _expressions.CheckArgument(call.Args[i], emitted.Parameters[i].Type);
                    if (argument.IsError)
                    {
                        return Result<TStmt>.Fail(argument.Error!);
                    }

                    arguments.Add(argument.Value);
                }

                return new TEmit(emitted.Port, arguments, at);
            }

            case CallStmt call:
            {
                var expression = _expressions.Check(call.Call);
                return expression.IsError ? Result<TStmt>.Fail(expression.Error!) : new TCallStatement(expression.Value, at);
            }

            case IfStmt iff:
            {
                var condition = _expressions.Check(iff.Condition);
                if (condition.IsError)
                {
                    return Result<TStmt>.Fail(condition.Error!);
                }

                if (Bool(condition.Value, iff.Condition.At, _scope.Inferring) is { } notBool)
                {
                    return Result<TStmt>.Fail(notBool);
                }

                var then = Block(Branch(iff.Then), insideLoop);
                if (then.IsError)
                {
                    return Result<TStmt>.Fail(then.Error!);
                }

                var otherwise = iff.Else is null ? Result<IReadOnlyList<TStmt>>.Ok([]) : Block(Branch(iff.Else), insideLoop);
                return otherwise.IsError ? Result<TStmt>.Fail(otherwise.Error!) : new TIf(condition.Value, then.Value, otherwise.Value, at);
            }

            case WhileStmt loop:
            {
                var condition = _expressions.Check(loop.Condition);
                if (condition.IsError)
                {
                    return Result<TStmt>.Fail(condition.Error!);
                }

                if (Bool(condition.Value, loop.Condition.At, _scope.Inferring) is { } notBool)
                {
                    return Result<TStmt>.Fail(notBool);
                }

                var body = Block(loop.Body.Body, insideLoop: true);
                return body.IsError ? Result<TStmt>.Fail(body.Error!) : new TWhile(condition.Value, body.Value, at);
            }

            case ForEachStmt each:
                return Each(each, at);

            case TryStmt guard:
            {
                // A break inside the body still leaves the loop the try sits in.
                var body = Block(guard.Body.Body, insideLoop);
                if (body.IsError)
                {
                    return Result<TStmt>.Fail(body.Error!);
                }

                // The caught error is declared after its body, so the body cannot read it.
                var caught = _scope.Declare(guard.ErrorName, TypeCatalog.Error, at);
                if (caught.IsError)
                {
                    return Result<TStmt>.Fail(caught.Error!);
                }

                var recover = Block(guard.Recover.Body, insideLoop: false);
                return recover.IsError ? Result<TStmt>.Fail(recover.Error!) : new TTry(body.Value, caught.Value.Index, recover.Value, at);
            }

            case ReturnStmt ret:
            {
                if (_function is null)
                {
                    return Result<TStmt>.Fail(Fail("return belongs in a function.", statement.At, "a function", "return"));
                }

                if (ret.Value is null)
                {
                    if (_function.Returns.Kind != FieldKind.Raw)
                    {
                        return Result<TStmt>.Fail(Fail("return gives a value elsewhere in this function, and nothing here.", statement.At, "a value", "nothing"));
                    }

                    if (!_scope.Inferring)
                    {
                        _function.Returns = TypeCatalog.Nothing;
                    }

                    ReturnsNothing = true;
                    return new TReturn(null, at);
                }

                var value = _expressions.Check(ret.Value);
                if (value.IsError)
                {
                    return Result<TStmt>.Fail(value.Error!);
                }

                if (_function.Returns == TypeCatalog.Nothing)
                {
                    return Result<TStmt>.Fail(Fail("return gives nothing elsewhere in this function, and a value here.", statement.At, "nothing", TypeCatalog.NameOf(value.Value.Type)));
                }

                if (value.Value.Type == TypeCatalog.Unknown)
                {
                    if (_function.Returns is { } known && known != TypeCatalog.Unknown)
                    {
                        value = _expressions.CheckAs(ret.Value, known);
                        if (value.IsError)
                        {
                            return Result<TStmt>.Fail(value.Error!);
                        }
                    }
                    else
                    {
                        return new TReturn(value.Value, at);
                    }
                }

                _returns.Add(value.Value);
                if (_function.Returns == TypeCatalog.Unknown)
                {
                    _function.Returns = value.Value.Type;
                }
                else if (_function.Returns != value.Value.Type)
                {
                    // An Int returned where a Float was is a Float; anything else is two return types.
                    if (_function.Returns.Kind == FieldKind.Int && value.Value.Type.Kind == FieldKind.Float)
                    {
                        _function.Returns = FieldType.Float;
                    }
                    else if (!TypeCatalog.Widens(value.Value.Type, _function.Returns))
                    {
                        return Result<TStmt>.Fail(Fail($"This returns a {TypeCatalog.NameOf(value.Value.Type)}, and the function already returns a {TypeCatalog.NameOf(_function.Returns)}.", statement.At, TypeCatalog.NameOf(_function.Returns), TypeCatalog.NameOf(value.Value.Type)));
                    }
                }

                return new TReturn(value.Value, at);
            }

            case BreakStmt:
                return insideLoop ? new TBreak(at) : Result<TStmt>.Fail(Fail("break belongs inside a loop.", statement.At, "inside a loop", "break"));
            case ContinueStmt:
                return insideLoop ? new TContinue(at) : Result<TStmt>.Fail(Fail("continue belongs inside a loop.", statement.At, "inside a loop", "continue"));
            case BlockStmt block:
            {
                var typed = Block(block.Body, insideLoop);
                return typed.IsError ? Result<TStmt>.Fail(typed.Error!) : new TBlock(typed.Value, at);
            }

            default:
                return Result<TStmt>.Fail(Fail($"A {statement.GetType().Name} is not a statement.", statement.At, "a statement", string.Empty));
        }
    }

    private static HearthError Fail(string message, Span at, string expected, string found) =>
        new HearthError(ErrorCode.ValidationFailed, message, TypeCatalog.Where(Source.Of(at)), Source.Of(at)).WithDetail("expected", expected).WithDetail("found", found);
}
