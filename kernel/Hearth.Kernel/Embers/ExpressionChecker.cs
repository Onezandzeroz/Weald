using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Kindling;
using Hearth.Kindling.Grammar;
using BinaryOp = Hearth.Kindling.Grammar.BinaryOp;
using UnaryOp = Hearth.Kindling.Grammar.UnaryOp;

namespace Hearth.Kernel.Embers;

/// <summary>Reads a context value provided by an ancestor. Context values arrive with `provide` and `use`.</summary>
public sealed record TUse(string Name, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>
/// Checks one expression against an Ember's variables: resolves names, applies the unit arithmetic
/// of the type catalogue, lifts delay primitives into nodes, and returns a typed tree or the first
/// error with its span. One checker serves an Ember; the delay nodes it lifts are collected on it.
/// </summary>
public sealed class ExpressionChecker
{
    private readonly IReadOnlyDictionary<string, Variable> _variables;

    private readonly Func<string, string, Result<FieldType>>? _external;

    private readonly Func<string, Result<FieldType>>? _context;

    private readonly List<DelaySpec> _delays = [];

    public ExpressionChecker(IEnumerable<Variable> variables, Func<string, Result<FieldType>>? context = null)
        : this(variables, null, context)
    {
    }

    public ExpressionChecker(IEnumerable<Variable> variables, Func<string, string, Result<FieldType>>? external, Func<string, Result<FieldType>>? context)
    {
        _variables = variables.ToDictionary(static v => v.Name, StringComparer.Ordinal);
        _external = external;
        _context = context;
    }

    /// <summary>The delay primitives lifted out of the expressions checked so far, in source order.</summary>
    public IReadOnlyList<DelaySpec> Delays => _delays;

    public Result<TExpr> Check(Expr expr) => Visit(expr, sampled: false);

    /// <summary>Types an expression that must have a given type, converting an Int to a Float where that is wanted.</summary>
    public Result<TExpr> CheckAs(Expr expr, FieldType type)
    {
        var result = Visit(expr, sampled: false);
        if (result.IsError)
        {
            return result;
        }

        return Convert(result.Value, type) ?? Result<TExpr>.Fail(Fail($"{TypeCatalog.NameOf(result.Value.Type)} where a {TypeCatalog.NameOf(type)} is needed.", expr.At, TypeCatalog.NameOf(type), TypeCatalog.NameOf(result.Value.Type)));
    }

    private Result<TExpr> Visit(Expr expr, bool sampled)
    {
        switch (expr)
        {
            case NumberExpr number:
            {
                var (type, value) = number.Unit switch
                {
                    "deg" => (FieldType.Angle, (Value)new AngleValue(number.Value * Math.PI / 180.0)),
                    "rad" => (FieldType.Angle, new AngleValue(number.Value)),
                    "s" => (FieldType.Duration, new DurationValue(number.Value)),
                    "ms" => (FieldType.Duration, new DurationValue(number.Value / 1000.0)),
                    _ when number.IsInteger => (FieldType.Int, new IntValue((long)number.Value)),
                    _ => (FieldType.Float, new FloatValue(number.Value)),
                };
                return new TConst(value, type, Source.Of(number.At));
            }

            case StringExpr text:
                return new TConst(new StringValue(text.Value), FieldType.String, Source.Of(text.At));
            case ColorExpr colour:
                return new TConst(new ColorValue(colour.R / 255.0, colour.G / 255.0, colour.B / 255.0, colour.A / 255.0), FieldType.Color, Source.Of(colour.At));
            case BoolExpr boolean:
                return new TConst(new BoolValue(boolean.Value), FieldType.Bool, Source.Of(boolean.At));
            case NoneExpr none:
                return new TNone(Source.Of(none.At));
            case NameExpr name:
            {
                if (!_variables.TryGetValue(name.Name, out var variable))
                {
                    return Result<TExpr>.Fail(Fail($"\"{name.Name}\" is not declared in this Ember.", name.At, "a param, input, state, signal or parameter of this Ember", name.Name));
                }

                return new TLoad(variable, sampled, Source.Of(name.At));
            }

            case QualifiedExpr qualified:
            {
                if (_external is null)
                {
                    return Result<TExpr>.Fail(Fail($"{qualified.Type}.{qualified.Member} names something outside the Ember, and nothing here resolves it.", qualified.At, "a name of this Ember", qualified.Type + "." + qualified.Member));
                }

                var resolved = _external(qualified.Type, qualified.Member);
                return resolved.IsError
                    ? Result<TExpr>.Fail(resolved.Error!)
                    : new TExternal(qualified.Type, qualified.Member, resolved.Value, Source.Of(qualified.At));
            }

            case MemberExpr member:
            {
                var target = Visit(member.Target, sampled);
                if (target.IsError)
                {
                    return target;
                }

                var type = TypeCatalog.Member(target.Value.Type, member.Name);
                return type is null
                    ? Result<TExpr>.Fail(Fail($"A {TypeCatalog.NameOf(target.Value.Type)} has no member \"{member.Name}\".", member.At, "a member of " + TypeCatalog.NameOf(target.Value.Type), member.Name))
                    : new TMember(target.Value, member.Name, type, Source.Of(member.At));
            }

            case CallExpr { Receiver: null } call:
                return Call(call, sampled);

            case CallExpr call:
                return Result<TExpr>.Fail(Fail($"{Syntax.Print(call)} is a call on a value, which an expression cannot make.", call.At, "a function or a built-in", Syntax.Print(call)));

            case UnaryExpr unary:
            {
                var operand = Visit(unary.Operand, sampled);
                if (operand.IsError)
                {
                    return operand;
                }

                var type = TypeCatalog.Unary(unary.Op, operand.Value.Type, Source.Of(unary.At));
                return type.IsError ? Result<TExpr>.Fail(type.Error!) : new TUnary(unary.Op, operand.Value, type.Value, Source.Of(unary.At));
            }

            case BinaryExpr binary:
                return Binary(binary, sampled);

            case ConditionalExpr conditional:
            {
                var condition = Visit(conditional.Condition, sampled);
                var then = Visit(conditional.Then, sampled);
                var otherwise = Visit(conditional.Else, sampled);
                if (condition.IsError)
                {
                    return condition;
                }

                if (then.IsError)
                {
                    return then;
                }

                if (otherwise.IsError)
                {
                    return otherwise;
                }

                if (condition.Value.Type != FieldType.Bool)
                {
                    return Result<TExpr>.Fail(Fail("A conditional asks a question, so its condition is a Bool.", conditional.Condition.At, "a Bool", TypeCatalog.NameOf(condition.Value.Type)));
                }

                var branches = Branches(then.Value, otherwise.Value);
                return branches is { } pair
                    ? new TConditional(condition.Value, pair.Then, pair.Else, pair.Then.Type, Source.Of(conditional.At))
                    : Result<TExpr>.Fail(Fail($"The branches of a conditional are a {TypeCatalog.NameOf(then.Value.Type)} and a {TypeCatalog.NameOf(otherwise.Value.Type)}.", conditional.At, "one type for both branches", "two types"));
            }

            case UseExpr use:
            {
                if (_context is null)
                {
                    return Result<TExpr>.Fail(Fail($"\"{use.Name}\" is not provided here.", use.At, "a provided context value", use.Name));
                }

                var provided = _context(use.Name);
                return provided.IsError ? Result<TExpr>.Fail(provided.Error!) : new TUse(use.Name, provided.Value, Source.Of(use.At));
            }

            default:
                return Result<TExpr>.Fail(Fail($"A {expr.GetType().Name} is not an expression.", expr.At, "an expression", Syntax.Print(expr)));
        }
    }

    private Result<TExpr> Binary(BinaryExpr binary, bool sampled)
    {
        var left = Visit(binary.Left, sampled);
        var right = Visit(binary.Right, sampled);
        if (left.IsError)
        {
            return left;
        }

        if (right.IsError)
        {
            return right;
        }

        // `x == none` and `x != none` type the none as x's own reference type.
        if (binary.Op is BinaryOp.Equal or BinaryOp.NotEqual)
        {
            left = TypeNone(left.Value, right.Value.Type);
            right = TypeNone(right.Value, left.Value.Type);
        }

        if (left.Value is TNone || right.Value is TNone)
        {
            return Result<TExpr>.Fail(Fail("`none` only compares with a reference.", binary.At, "a reference beside none", "none"));
        }

        // An Int beside a Float, an angle, a duration or a time is a Float.
        var l = left.Value;
        var r = right.Value;
        if (l.Type.Kind == FieldKind.Int && TypeCatalog.IsFloatFamily(r.Type))
        {
            l = new TConvert(l, FieldType.Float, l.At);
        }
        else if (r.Type.Kind == FieldKind.Int && TypeCatalog.IsFloatFamily(l.Type))
        {
            r = new TConvert(r, FieldType.Float, r.At);
        }

        var type = TypeCatalog.Binary(binary.Op, l.Type, r.Type, Source.Of(binary.At), Source.Of(binary.Left.At), Source.Of(binary.Right.At));
        return type.IsError ? Result<TExpr>.Fail(type.Error!) : new TBinary(binary.Op, l, r, type.Value, Source.Of(binary.At));
    }

    private static TExpr TypeNone(TExpr expr, FieldType beside) => expr is TNone none && beside.Kind == FieldKind.Ref ? new TConst(RefValue.None, beside, none.At) : expr;

    /// <summary>Puts the branches of a conditional on one type: an Int beside a Float is a Float.</summary>
    private static (TExpr Then, TExpr Else)? Branches(TExpr then, TExpr otherwise)
    {
        if (then.Type == otherwise.Type)
        {
            return (then, otherwise);
        }

        if (then.Type.Kind == FieldKind.Int && TypeCatalog.IsFloatFamily(otherwise.Type))
        {
            return (new TConvert(then, FieldType.Float, then.At), otherwise);
        }

        if (otherwise.Type.Kind == FieldKind.Int && TypeCatalog.IsFloatFamily(then.Type))
        {
            return (then, new TConvert(otherwise, FieldType.Float, otherwise.At));
        }

        return null;
    }

    /// <summary>Converts a typed tree to a type when the catalogue allows it, or null when it does not.</summary>
    private static TExpr? Convert(TExpr expr, FieldType to)
    {
        if (expr.Type == to)
        {
            return expr;
        }

        if (expr is TNone none && to.Kind == FieldKind.Ref)
        {
            return new TConst(RefValue.None, to, none.At);
        }

        return TypeCatalog.Widens(expr.Type, to) ? new TConvert(expr, to, expr.At) : null;
    }

    private Result<TExpr> Call(CallExpr call, bool sampled)
    {
        var name = call.Name;
        var arity = call.Args.Count;
        Result<TExpr> Arg(int index) => Visit(call.Args[index], sampled);

        switch (name)
        {
            case "smooth" when arity == 2:
            {
                var input = Arg(0);
                var over = Arg(1);
                if (input.IsError)
                {
                    return input;
                }

                if (over.IsError)
                {
                    return over;
                }

                var source = Convert(input.Value, FieldType.Float) ?? input.Value;
                if (source.Type is not ({ Kind: FieldKind.Float } or { Kind: FieldKind.Angle }))
                {
                    return Result<TExpr>.Fail(Fail("`smooth` eases a Float or an Angle.", call.Args[0].At, "a Float or an Angle", TypeCatalog.NameOf(input.Value.Type)));
                }

                var duration = Convert(over.Value, FieldType.Duration) ?? over.Value;
                if (duration.Type != FieldType.Duration)
                {
                    return Result<TExpr>.Fail(Fail("`smooth` takes its time as a Duration, such as 0.6 s.", call.Args[1].At, "a Duration", TypeCatalog.NameOf(over.Value.Type)));
                }

                return Lift(DelayKind.Smooth, call, sampled, [source, duration], source.Type);
            }

            case "previous" when arity == 1:
            {
                var value = Arg(0);
                return value.IsError ? value : Lift(DelayKind.Previous, call, sampled, [value.Value], value.Value.Type);
            }

            case "delay" when arity == 2:
            {
                var value = Arg(0);
                var by = Arg(1);
                if (value.IsError)
                {
                    return value;
                }

                if (by.IsError)
                {
                    return by;
                }

                var duration = Convert(by.Value, FieldType.Duration) ?? by.Value;
                if (duration.Type != FieldType.Duration)
                {
                    return Result<TExpr>.Fail(Fail("`delay` takes its time as a Duration, such as 0.6 s.", call.Args[1].At, "a Duration", TypeCatalog.NameOf(by.Value.Type)));
                }

                return Lift(DelayKind.Delay, call, sampled, [value.Value, duration], value.Value.Type);
            }

            case "sample" when arity == 1:
            {
                // A sampled read keeps its tree and marks every variable it reads, so no dependency is wired for them.
                var value = Visit(call.Args[0], sampled: true);
                return value.IsError ? value : Resample(value.Value, sampled: true);
            }

            case "abs" when arity == 1:
                return Numeric(call, sampled, static t => t);
            case "floor" or "ceil" or "round" when arity == 1:
                return Numeric(call, sampled, static _ => FieldType.Int);
            case "sqrt" when arity == 1:
                return Numeric(call, sampled, static _ => FieldType.Float);
            case "min" or "max" when arity == 2:
            case "clamp" when arity == 3:
            {
                // Every argument takes the type of the first, with an Int beside a Float becoming a Float.
                var first = Arg(0);
                if (first.IsError)
                {
                    return first;
                }

                if (!TypeCatalog.IsNumeric(first.Value.Type))
                {
                    return Result<TExpr>.Fail(Fail($"`{name}` takes numbers, and the first is a {TypeCatalog.NameOf(first.Value.Type)}.", call.Args[0].At, "a number", TypeCatalog.NameOf(first.Value.Type)));
                }

                var common = first.Value.Type;
                var arguments = new List<TExpr>();
                for (var i = 0; i < arity; i++)
                {
                    var argument = i == 0 ? first.Value : Arg(i);
                    if (argument.IsError)
                    {
                        return Result<TExpr>.Fail(argument.Error!);
                    }

                    var converted = Convert(argument.Value, common);
                    if (converted is null && common.Kind == FieldKind.Int && argument.Value.Type.Kind == FieldKind.Float)
                    {
                        arguments = arguments.Select(a => (TExpr)new TConvert(a, FieldType.Float, a.At)).ToList();
                        common = FieldType.Float;
                        converted = argument.Value;
                    }

                    if (converted is null)
                    {
                        return Result<TExpr>.Fail(Fail($"`{name}` takes one kind of number, and argument {i + 1} is a {TypeCatalog.NameOf(argument.Value.Type)} beside a {TypeCatalog.NameOf(common)}.", call.Args[i].At, TypeCatalog.NameOf(common), TypeCatalog.NameOf(argument.Value.Type)));
                    }

                    arguments.Add(converted);
                }

                return new TCall(name == "min" ? BuiltIn.Min : name == "max" ? BuiltIn.Max : BuiltIn.Clamp, arguments, common, Source.Of(call.At));
            }

            case "lerp" when arity == 3:
                return Floats(call, sampled, BuiltIn.Lerp, FieldType.Float, 3);
            case "now" when arity == 0:
                return new TCall(BuiltIn.Now, [], FieldType.Time, Source.Of(call.At));
            case "vec" when arity == 3:
                return Floats(call, sampled, BuiltIn.Vec, FieldType.Vector, 3);
            case "color" when arity == 4:
                return Floats(call, sampled, BuiltIn.Color, FieldType.Color, 4);

            default:
                return Result<TExpr>.Fail(Fail(arity switch
                {
                    _ when name is "smooth" or "previous" or "delay" or "sample" or "abs" or "floor" or "ceil" or "round" or "sqrt" or "min" or "max" or "clamp" or "lerp" or "now" or "vec" or "color" => $"`{name}` takes {ArgumentsOf(name)} argument(s), not {arity}.",
                    _ => $"Nothing named \"{name}\" is called here: it is not a built-in, and a function is a statement, not an expression.",
                }, call.At, "a built-in with its arguments", Syntax.Print(call)));
        }
    }

    private TExpr Lift(DelayKind kind, CallExpr call, bool sampled, IReadOnlyList<TExpr> arguments, FieldType type)
    {
        var spec = new DelaySpec(kind, $"{call.Name}#{_delays.Count + 1} at line {call.At.Line}", arguments, type, Source.Of(call.At)) { Index = _delays.Count };
        _delays.Add(spec);
        return new TDelay(spec, sampled, Source.Of(call.At));
    }

    private Result<TExpr> Numeric(CallExpr call, bool sampled, Func<FieldType, FieldType> result)
    {
        var argument = Visit(call.Args[0], sampled);
        if (argument.IsError)
        {
            return argument;
        }

        return TypeCatalog.IsNumeric(argument.Value.Type)
            ? new TCall(Enum.Parse<BuiltIn>(call.Name, true), [argument.Value], result(argument.Value.Type), Source.Of(call.At))
            : Result<TExpr>.Fail(Fail($"`{call.Name}` takes a number, and this is a {TypeCatalog.NameOf(argument.Value.Type)}.", call.Args[0].At, "a number", TypeCatalog.NameOf(argument.Value.Type)));
    }

    private Result<TExpr> Floats(CallExpr call, bool sampled, BuiltIn builtIn, FieldType result, int count)
    {
        var arguments = FloatArguments(call, sampled, count, out var error);
        return error is null ? new TCall(builtIn, arguments, result, Source.Of(call.At)) : Result<TExpr>.Fail(error);
    }

    private List<TExpr> FloatArguments(CallExpr call, bool sampled, int count, out HearthError? error)
    {
        error = null;
        var arguments = new List<TExpr>();
        for (var i = 0; i < count; i++)
        {
            var argument = Visit(call.Args[i], sampled);
            if (argument.IsError)
            {
                error = argument.Error;
                return arguments;
            }

            var converted = Convert(argument.Value, FieldType.Float);
            if (converted is null)
            {
                error = Fail($"Argument {i + 1} of `{call.Name}` is a {TypeCatalog.NameOf(argument.Value.Type)}, where a Float is needed.", call.Args[i].At, "a Float", TypeCatalog.NameOf(argument.Value.Type));
                return arguments;
            }

            arguments.Add(converted);
        }

        return arguments;
    }

    /// <summary>Marks every read under a tree as sampled, so the runtime wires no dependency for it.</summary>
    private static TExpr Resample(TExpr expr, bool sampled)
    {
        switch (expr)
        {
            case TLoad load:
                return load with { Sampled = sampled || load.Sampled };
            case TDelay delay:
                return delay with { Sampled = sampled || delay.Sampled };
            case TMember member:
                return member with { Target = Resample(member.Target, sampled) };
            case TCall call:
                return call with { Arguments = call.Arguments.Select(a => Resample(a, sampled)).ToArray() };
            case TUnary unary:
                return unary with { Operand = Resample(unary.Operand, sampled) };
            case TBinary binary:
                return binary with { Left = Resample(binary.Left, sampled), Right = Resample(binary.Right, sampled) };
            case TConditional conditional:
                return conditional with { Condition = Resample(conditional.Condition, sampled), Then = Resample(conditional.Then, sampled), Else = Resample(conditional.Else, sampled) };
            case TConvert convert:
                return convert with { Operand = Resample(convert.Operand, sampled) };
            default:
                return expr;
        }
    }

    private static string ArgumentsOf(string name) => name switch
    {
        "smooth" or "delay" => "two",
        "previous" or "sample" or "abs" or "floor" or "ceil" or "round" or "sqrt" => "one",
        "min" or "max" => "two",
        "clamp" or "lerp" => "three",
        "now" => "no",
        "vec" => "three",
        _ => "four",
    };

    private static HearthError Fail(string message, Span at, string expected, string found) =>
        new HearthError(ErrorCode.ValidationFailed, message, TypeCatalog.Where(Source.Of(at)), Source.Of(at)).WithDetail("expected", expected).WithDetail("found", found);
}

/// <summary>`none` before its type is known: it takes the type of the reference it is compared with or written to.</summary>
public sealed record TNone(SourceSpan At) : TExpr(FieldType.Raw, At);
