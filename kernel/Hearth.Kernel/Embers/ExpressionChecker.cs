using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Kindling;
using Hearth.Kindling.Grammar;
using BinaryOp = Hearth.Kindling.Grammar.BinaryOp;
using UnaryOp = Hearth.Kindling.Grammar.UnaryOp;

namespace Hearth.Kernel.Embers;

/// <summary>`none` before its type is known: it takes the type of the reference it is compared with or written to.</summary>
public sealed record TNone(SourceSpan At) : TExpr(FieldType.Raw, At);

/// <summary>An event of the Ember as the checker sees it: its port number and its parameters with their types.</summary>
public sealed record EventSignature(int Port, IReadOnlyList<(string Name, FieldType Type)> Parameters, SourceSpan At);

/// <summary>
/// What a function or handler body is checked against: its locals, the Ember's functions and events,
/// and, while signatures are being found, whether it is inferring. A scope that only ever checks
/// expressions, such as a signal's or a guard's, calls only functions that write nothing.
/// </summary>
public sealed class CheckScope
{
    private readonly Dictionary<string, Local> _locals = new(StringComparer.Ordinal);

    private readonly ISet<string> _taken;

    public CheckScope(ISet<string> taken, bool expressionsOnly = false)
    {
        _taken = taken;
        ExpressionsOnly = expressionsOnly;
    }

    public IReadOnlyDictionary<string, Local> Locals => _locals;

    /// <summary>The Ember's functions by name, each carrying its number among them.</summary>
    public IReadOnlyDictionary<string, FunctionSignature> Functions { get; init; } = new Dictionary<string, FunctionSignature>();

    /// <summary>The Ember's own events by name.</summary>
    public IReadOnlyDictionary<string, EventSignature> Events { get; init; } = new Dictionary<string, EventSignature>();

    /// <summary>True while parameter types are being found: a type not yet known is no error.</summary>
    public bool Inferring { get; init; }

    /// <summary>True for a scope that checks expressions only, where a function that writes or emits may not be called.</summary>
    public bool ExpressionsOnly { get; set; }

    public int Count => _locals.Count;

    public Local? Local(string name) => _locals.GetValueOrDefault(name);

    /// <summary>Puts a parameter that persists across the inference passes at the next local slot. Its slot is where a call passes its argument.</summary>
    public void AddParameter(Local local)
    {
        _locals[local.Name] = local;
    }

    /// <summary>Declares a local: the named error of a recover block. It may not hide a value of the Ember or a parameter.</summary>
    public Result<Local> Declare(string name, FieldType? type, SourceSpan at)
    {
        if (_taken.Contains(name))
        {
            return Result<Local>.Fail(Fail($"\"{name}\" names a value of this Ember, so it cannot also name a parameter or a caught error.", at, "a name of its own", name));
        }

        if (_locals.ContainsKey(name))
        {
            return Result<Local>.Fail(Fail($"\"{name}\" is declared twice in this function or handler.", at, "a name declared once", name));
        }

        var local = new Local(name, _locals.Count) { Type = type, BoundAt = type is null ? null : at };
        _locals[name] = local;
        return local;
    }

    /// <summary>
    /// Gives an untyped local the type of its first use that shows it, and returns the tree with the
    /// local typed. A local already of another type keeps its type and the conflict is noted.
    /// </summary>
    public TExpr Bind(TExpr candidate, FieldType type, SourceSpan at)
    {
        if (type == TypeCatalog.Unknown)
        {
            return candidate;
        }

        // A use names no type of its own: it takes the type of the place it is written, as an open parameter does.
        if (candidate is TUse { Use.Type: null } untyped)
        {
            untyped.Use.Type = type;
            untyped.Use.BoundAt = at;
            return untyped with { Type = type };
        }

        if (candidate is not TLocal local || local.Local.Type is not null)
        {
            return candidate;
        }

        local.Local.Type = type;
        local.Local.BoundAt = at;
        return local with { Type = type };
    }

    /// <summary>True when a local bound at two places was used at a type other than the one it took. The fault names both uses.</summary>
    public bool Rebound(Local local, FieldType type, SourceSpan at, out HearthError? conflict) => Rebound(local.Name, local.Type, local.BoundAt, type, at, out conflict);

    /// <summary>True when a use is read at two types. The fault names both places.</summary>
    public bool Rebound(ContextUse use, FieldType type, SourceSpan at, out HearthError? conflict) => Rebound(use.Name, use.Type, use.BoundAt, type, at, out conflict);

    private static bool Rebound(string name, FieldType? bound, SourceSpan? boundAt, FieldType type, SourceSpan at, out HearthError? conflict)
    {
        conflict = null;
        if (bound is null || bound == type || type == TypeCatalog.Unknown)
        {
            return false;
        }

        // An Int where a Float-family type is wanted widens; anything else is two types for one name.
        if (bound.Kind == FieldKind.Int && TypeCatalog.Widens(bound, type))
        {
            return false;
        }

        conflict = Fail($"\"{name}\" is a {TypeCatalog.NameOf(bound)} where a {TypeCatalog.NameOf(type)} is needed.", at, TypeCatalog.NameOf(type), TypeCatalog.NameOf(bound))
            .WithDetail("bound", boundAt is { } first ? $"line:{first.Line} column:{first.Column}" : string.Empty);
        return true;
    }

    private static HearthError Fail(string message, SourceSpan at, string expected, string found) =>
        new HearthError(ErrorCode.ValidationFailed, message, TypeCatalog.Where(at), at).WithDetail("expected", expected).WithDetail("found", found);
}

/// <summary>
/// Checks one expression against an Ember's variables and the running function's locals: resolves
/// names, applies the unit arithmetic of the type catalogue, lifts delay primitives into nodes, and
/// returns a typed tree or the first error with its span. One checker serves an Ember; the delay
/// nodes it lifts are collected on it.
/// </summary>
public sealed class ExpressionChecker
{
    private readonly IReadOnlyDictionary<string, Variable> _variables;

    private readonly CheckScope? _scope;

    private readonly Func<string, string, Result<FieldType>>? _external;

    private readonly Func<string, SourceSpan, Result<ContextUse>>? _context;

    private readonly List<DelaySpec> _delays = [];

    public ExpressionChecker(IEnumerable<Variable> variables, CheckScope? scope = null, Func<string, string, Result<FieldType>>? external = null, Func<string, SourceSpan, Result<ContextUse>>? context = null)
    {
        _variables = variables.ToDictionary(static v => v.Name, StringComparer.Ordinal);
        _scope = scope;
        _external = external;
        _context = context;
    }

    /// <summary>The delay primitives lifted out of the expressions checked so far, in source order.</summary>
    public IReadOnlyList<DelaySpec> Delays => _delays;

    private bool Inferring => _scope?.Inferring == true;

    private bool ExpressionsOnly => _scope?.ExpressionsOnly == true;

    public Result<TExpr> Check(Expr expr) => Visit(expr, sampled: false);

    /// <summary>Types an expression that must have a given type, converting an Int to a Float where that is wanted, and giving an untyped local that type.</summary>
    public Result<TExpr> CheckAs(Expr expr, FieldType type) => Typed(expr, type);

    /// <summary>Checks one argument of a call against the type its parameter takes, giving an untyped local that type.</summary>
    public Result<TExpr> CheckArgument(Expr argument, FieldType parameter) => Typed(argument, parameter);

    /// <summary>
    /// Checks an expression at a type. The fault names both uses when a parameter was bound at one
    /// type and is wanted at another here.
    /// </summary>
    private Result<TExpr> Typed(Expr expr, FieldType type)
    {
        // A list or dictionary literal is built at the type of the place it is written.
        if (expr is ListExpr && type.Kind is FieldKind.List or FieldKind.Array)
        {
            return ListLiteral((ListExpr)expr, type);
        }

        if (expr is MapExpr && type.Kind == FieldKind.Map)
        {
            return MapLiteral((MapExpr)expr, type);
        }

        if (expr is ListExpr && type.Kind == FieldKind.Bag)
        {
            return Result<TExpr>.Fail(Fail("A bag has no literal: its ids are minted as items are added. Declare it with no default for an empty bag.", expr.At, "no literal", "[]"));
        }

        var visited = Visit(expr, sampled: false);
        if (visited.IsError)
        {
            return visited;
        }

        var bound = _scope?.Bind(visited.Value, type, Source.Of(expr.At)) ?? visited.Value;
        if (Convert(bound, type) is { } converted)
        {
            return converted;
        }

        if (_scope is not null && bound is TLocal local && _scope.Rebound(local.Local, type, Source.Of(expr.At), out var conflict) && conflict is not null)
        {
            return Result<TExpr>.Fail(conflict);
        }

        if (_scope is not null && bound is TUse use && _scope.Rebound(use.Use, type, Source.Of(expr.At), out var useConflict) && useConflict is not null)
        {
            return Result<TExpr>.Fail(useConflict);
        }

        return Result<TExpr>.Fail(Fail($"{TypeCatalog.NameOf(bound.Type)} where a {TypeCatalog.NameOf(type)} is needed.", expr.At, TypeCatalog.NameOf(type), TypeCatalog.NameOf(bound.Type)));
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
                if (_variables.TryGetValue(name.Name, out var variable))
                {
                    return new TLoad(variable, sampled, Source.Of(name.At));
                }

                if (_scope?.Local(name.Name) is { } local)
                {
                    return new TLocal(local, local.Type ?? TypeCatalog.Unknown, Source.Of(name.At));
                }

                return Result<TExpr>.Fail(Fail($"\"{name.Name}\" is not declared in this Ember.", name.At, "a param, input, state, signal or parameter of this Ember", name.Name));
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

                // A member shows its owner's type: a component shows a vector, a colour or a quaternion; `name` shows a resident.
                var open = target.Value is TLocal { Local.Type: null } or TUse { Use.Type: null };
                if (_scope is not null && open && TypeCatalog.OwnerOf(member.Name) is { } shown)
                {
                    target = _scope.Bind(target.Value, shown, Source.Of(member.At));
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

                if (Inferring && operand.Value.Type == TypeCatalog.Unknown)
                {
                    return new TUnary(unary.Op, operand.Value, TypeCatalog.Unknown, Source.Of(unary.At));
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

                // A branch shows the other branch's type.
                if (_scope is not null)
                {
                    if (then.Value.Type != TypeCatalog.Unknown)
                    {
                        otherwise = _scope.Bind(otherwise.Value, then.Value.Type, Source.Of(conditional.Else.At));
                    }
                    else
                    {
                        then = _scope.Bind(then.Value, otherwise.Value.Type, Source.Of(conditional.Then.At));
                    }
                }

                var branches = Branches(then.Value, otherwise.Value);
                if (branches is null && Inferring && (then.Value.Type == TypeCatalog.Unknown || otherwise.Value.Type == TypeCatalog.Unknown))
                {
                    return new TConditional(condition.Value, then.Value, otherwise.Value, TypeCatalog.Unknown, Source.Of(conditional.At));
                }

                return branches is { } pair
                    ? new TConditional(condition.Value, pair.Then, pair.Else, pair.Then.Type, Source.Of(conditional.At))
                    : Result<TExpr>.Fail(Fail($"The branches of a conditional are a {TypeCatalog.NameOf(then.Value.Type)} and a {TypeCatalog.NameOf(otherwise.Value.Type)}.", conditional.At, "one type for both branches", "two types"));
            }

            case ListExpr list:
                return ListLiteral(list, null);
            case MapExpr map:
                return MapLiteral(map, null);

            case UseExpr use:
            {
                // A use is typed by the place it is written, which is why it is returned open until something shows its type.
                if (_context is null)
                {
                    return Result<TExpr>.Fail(Fail($"\"{use.Name}\" is not provided here.", use.At, "a provided context value", use.Name));
                }

                var bound = _context(use.Name, Source.Of(use.At));
                return bound.IsError ? Result<TExpr>.Fail(bound.Error!) : new TUse(bound.Value, sampled, bound.Value.Type ?? TypeCatalog.Unknown, Source.Of(use.At));
            }

            default:
                return Result<TExpr>.Fail(Fail($"A {expr.GetType().Name} is not an expression.", expr.At, "an expression", Syntax.Print(expr)));
        }
    }

    /// <summary>
    /// Checks a list literal. Written where a list or an array is wanted, its items take that type's
    /// element type; otherwise the items show it: they are of one type, with Ints and Floats read as
    /// Floats. A literal of constants only is one constant, so a param may default to it.
    /// </summary>
    private Result<TExpr> ListLiteral(ListExpr list, FieldType? asType)
    {
        var at = Source.Of(list.At);
        var items = new List<TExpr>(list.Items.Count);
        foreach (var item in list.Items)
        {
            var checkedItem = asType?.Element is { } element ? Typed(item, element) : Visit(item, sampled: false);
            if (checkedItem.IsError)
            {
                return checkedItem;
            }

            items.Add(checkedItem.Value);
        }

        if (asType is { } known)
        {
            return Fold(items, known, at);
        }

        if (items.Count == 0)
        {
            return LiteralWithoutType("An empty list literal is written where a list or an array is declared, which shows its items' type.", "a place with a list or array type", "[]", list.At, at, unknown => new TListLit([], unknown, at));
        }

        var unified = Unified(items.Select(static item => item.Type).ToArray(), list.Items[0].At, "a list literal");
        return unified.IsError ? Result<TExpr>.Fail(unified.Error!) : Fold(Widened(items, unified.Value), FieldType.ListOf(unified.Value), at);
    }

    /// <summary>Checks a dictionary literal: string keys that differ, and values that take the place's element type or show it.</summary>
    private Result<TExpr> MapLiteral(MapExpr map, FieldType? asType)
    {
        var at = Source.Of(map.At);
        if (asType is { Key: { } keyType } && keyType != FieldType.String)
        {
            return Result<TExpr>.Fail(Fail("A dictionary literal keys its values with strings, and this dictionary's keys are " + TypeCatalog.NameOf(keyType) + ".", map.At, "String keys", TypeCatalog.NameOf(keyType)));
        }

        if (map.Entries.Select(static entry => entry.Key).Distinct(StringComparer.Ordinal).Count() != map.Entries.Count)
        {
            return Result<TExpr>.Fail(Fail("A dictionary literal keys each value once.", map.At, "keys that differ", string.Join(", ", map.Entries.Select(static entry => entry.Key))));
        }

        var entries = new List<(string Key, TExpr Value)>(map.Entries.Count);
        foreach (var (key, expression) in map.Entries)
        {
            var value = asType?.Element is { } element ? Typed(expression, element) : Visit(expression, sampled: false);
            if (value.IsError)
            {
                return value;
            }

            entries.Add((key, value.Value));
        }

        if (asType is { } known)
        {
            return FoldMap(entries, known, at);
        }

        if (entries.Count == 0)
        {
            return LiteralWithoutType("An empty dictionary literal is written where a dictionary is declared, which shows its values' type.", "a place with a dictionary type", "{}", map.At, at, unknown => new TMapLit([], unknown, at));
        }

        var unified = Unified(entries.Select(static entry => entry.Value.Type).ToArray(), map.Entries[0].Value.At, "a dictionary literal");
        return unified.IsError
            ? Result<TExpr>.Fail(unified.Error!)
            : FoldMap(entries.Select(entry => (entry.Key, Widened([entry.Value], unified.Value)[0])).ToList(), FieldType.MapOf(FieldType.String, unified.Value), at);
    }

    /// <summary>A literal written where nothing shows its type: open while the parameters are still being found, a fault once they are.</summary>
    private Result<TExpr> LiteralWithoutType(string message, string expected, string found, Hearth.Kindling.Span at, SourceSpan source, Func<FieldType, TExpr> open) =>
        Inferring ? open(TypeCatalog.Unknown) : Result<TExpr>.Fail(Fail(message, at, expected, found));

    /// <summary>
    /// The one type a literal's items share, with Ints and Floats read as Floats. A type still
    /// unknown gives Unknown, which the inference passes resolve; a fault names the first two that differ.
    /// </summary>
    private static Result<FieldType> Unified(FieldType[] types, Hearth.Kindling.Span firstAt, string what)
    {
        if (types.Any(static type => type == TypeCatalog.Unknown))
        {
            return TypeCatalog.Unknown;
        }

        var distinct = types.Distinct().ToArray();
        if (distinct.Length == 1)
        {
            return distinct[0];
        }

        if (distinct.All(static type => type.Kind is FieldKind.Int or FieldKind.Float))
        {
            return FieldType.Float;
        }

        var other = types.First(type => type != types[0]);
        return Result<FieldType>.Fail(Fail($"The items of {what} are of one type, and these are a {TypeCatalog.NameOf(types[0])} and a {TypeCatalog.NameOf(other)}.", firstAt, TypeCatalog.NameOf(types[0]), TypeCatalog.NameOf(other)));
    }

    /// <summary>Ints where Floats belong, converted.</summary>
    private static List<TExpr> Widened(List<TExpr> items, FieldType shown) => shown == FieldType.Float
        ? items.Select(static item => item.Type.Kind == FieldKind.Int && Convert(item, FieldType.Float) is { } converted ? converted : item).ToList()
        : items;

    /// <summary>A literal of constants only is one constant, so a param may default to it; any other is built where it is evaluated.</summary>
    private static TExpr Fold(IReadOnlyList<TExpr> items, FieldType type, SourceSpan at)
    {
        if (items.All(static item => item is TConst))
        {
            var values = items.Select(static item => ((TConst)item).Value).ToArray();
            return new TConst(type.Kind == FieldKind.Array ? new ArrayValue(values) : new ListValue(values), type, at);
        }

        return new TListLit(items, type, at);
    }

    private static TExpr FoldMap(List<(string Key, TExpr Value)> entries, FieldType type, SourceSpan at) => entries.All(static entry => entry.Value is TConst)
        ? new TConst(new MapValue(entries.Select(static entry => new KeyValuePair<string, Value>(entry.Key, ((TConst)entry.Value).Value))), type, at)
        : new TMapLit(entries, type, at);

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

        // An operand shows the other's type, and an Int beside a Float, an angle, a duration or a time is a Float.
        // A unit shows a Float across `*` and `/`: `t * openAngle` makes `t` a Float, not a second Angle.
        var l = left.Value;
        var r = right.Value;
        if (_scope is not null)
        {
            l = _scope.Bind(l, Hint(binary.Op, r.Type), Source.Of(binary.Left.At));
            r = _scope.Bind(r, Hint(binary.Op, l.Type), Source.Of(binary.Right.At));
        }

        if (l.Type.Kind == FieldKind.Int && TypeCatalog.IsFloatFamily(r.Type))
        {
            l = new TConvert(l, FieldType.Float, l.At);
        }
        else if (r.Type.Kind == FieldKind.Int && TypeCatalog.IsFloatFamily(l.Type))
        {
            r = new TConvert(r, FieldType.Float, r.At);
        }

        if (Inferring && (l.Type == TypeCatalog.Unknown || r.Type == TypeCatalog.Unknown))
        {
            return new TBinary(binary.Op, l, r, TypeCatalog.Unknown, Source.Of(binary.At));
        }

        var type = TypeCatalog.Binary(binary.Op, l.Type, r.Type, Source.Of(binary.At), Source.Of(binary.Left.At), Source.Of(binary.Right.At));
        return type.IsError ? Result<TExpr>.Fail(type.Error!) : new TBinary(binary.Op, l, r, type.Value, Source.Of(binary.At));
    }

    private static TExpr TypeNone(TExpr expr, FieldType beside) => expr is TNone none && beside.Kind == FieldKind.Ref ? new TConst(RefValue.None, beside, none.At) : expr;

    /// <summary>The type an operand shows an untyped one beside it: its own, except that a unit shows a Float across `*` and `/`.</summary>
    private static FieldType Hint(BinaryOp op, FieldType other) =>
        op is BinaryOp.Multiply or BinaryOp.Divide && other.Kind is FieldKind.Angle or FieldKind.Duration or FieldKind.Time ? FieldType.Float : other;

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

    /// <summary>Checks one argument of a call against the type its parameter takes, giving an untyped local that type.</summary>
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
                return Extremes(call, sampled, name);
            case "lerp" when arity == 3:
                return Floats(call, sampled, BuiltIn.Lerp, FieldType.Float, 3);
            case "now" when arity == 0:
                return new TCall(BuiltIn.Now, [], FieldType.Time, Source.Of(call.At));
            case "vec" when arity == 3:
                return Floats(call, sampled, BuiltIn.Vec, FieldType.Vector, 3);
            case "color" when arity == 4:
                return Floats(call, sampled, BuiltIn.Color, FieldType.Color, 4);
            case "log" when arity == 1:
            {
                // A line in the host's log. It gives nothing, so only a statement calls it.
                var message = Visit(call.Args[0], sampled);
                if (message.IsError)
                {
                    return message;
                }

                var text = Convert(message.Value, FieldType.String) ?? message.Value;
                return text.Type == FieldType.String
                    ? new TCall(BuiltIn.Log, [text], TypeCatalog.Nothing, Source.Of(call.At))
                    : Result<TExpr>.Fail(Fail($"`log` takes a String, and this is a {TypeCatalog.NameOf(message.Value.Type)}.", call.Args[0].At, "a String", TypeCatalog.NameOf(message.Value.Type)));
            }

            case "count" or "clear" when arity == 1:
            {
                var collection = Visit(call.Args[0], sampled);
                if (collection.IsError)
                {
                    return collection;
                }

                if (!collection.Value.Type.IsCollection)
                {
                    return Result<TExpr>.Fail(Fail($"`{name}` takes a collection, and this is a {TypeCatalog.NameOf(collection.Value.Type)}.", call.Args[0].At, "a collection", TypeCatalog.NameOf(collection.Value.Type)));
                }

                return name == "count"
                    ? new TCall(BuiltIn.Count, [collection.Value], FieldType.Int, Source.Of(call.At))
                    : new TCall(BuiltIn.Clear, [collection.Value], collection.Value.Type, Source.Of(call.At));
            }

            case "contains" or "indexOf" or "remove" or "add" when arity == 2:
            {
                var collection = Visit(call.Args[0], sampled);
                if (collection.IsError)
                {
                    return collection;
                }

                var type = collection.Value.Type;
                var sequential = type.Kind is FieldKind.List or FieldKind.Array or FieldKind.Set;
                var keyed = type.Kind is FieldKind.Map or FieldKind.Bag;
                var takes = name switch
                {
                    "contains" => sequential || keyed,
                    "add" => sequential || type.Kind == FieldKind.Bag,
                    _ => sequential,
                };
                if (!takes)
                {
                    var wanted = name == "contains" ? "a collection" : name == "add" ? "a list, an array, a set or a bag; a dictionary takes setKey" : "a list, an array or a set";
                    return Result<TExpr>.Fail(Fail($"`{name}` takes {wanted}, and this is a {TypeCatalog.NameOf(type)}.", call.Args[0].At, wanted, TypeCatalog.NameOf(type)));
                }

                var item = CheckArgument(call.Args[1], name == "contains" && keyed ? FieldType.String : type.Element!);
                if (item.IsError)
                {
                    return item;
                }

                var (operation, returns) = name switch
                {
                    "contains" => (BuiltIn.Contains, FieldType.Bool),
                    "indexOf" => (BuiltIn.IndexOf, FieldType.Int),
                    "add" => (BuiltIn.Add, type),
                    _ => (BuiltIn.Remove, type),
                };
                return new TCall(operation, [collection.Value, item.Value], returns, Source.Of(call.At));
            }

            case "pick" or "removeAt" or "getKey" or "removeKey" when arity == 2:
            {
                var collection = Visit(call.Args[0], sampled);
                if (collection.IsError)
                {
                    return collection;
                }

                var type = collection.Value.Type;
                var sequential = type.Kind is FieldKind.List or FieldKind.Array or FieldKind.Set;
                var keyed = type.Kind is FieldKind.Map or FieldKind.Bag;
                var fits = name switch
                {
                    "pick" => type.IsCollection,
                    "removeAt" => sequential,
                    _ => keyed,
                };
                if (!fits)
                {
                    var wanted = name == "pick" ? "a collection" : name == "removeAt" ? "a list or an array" : "a dictionary or a bag";
                    return Result<TExpr>.Fail(Fail($"`{name}` takes {wanted}, and this is a {TypeCatalog.NameOf(type)}.", call.Args[0].At, wanted, TypeCatalog.NameOf(type)));
                }

                var second = CheckArgument(call.Args[1], keyed && name != "pick" ? FieldType.String : FieldType.Int);
                if (second.IsError)
                {
                    return second;
                }

                var (operation, returns) = name switch
                {
                    "pick" => (BuiltIn.Pick, sequential ? type.Element! : FieldType.String),
                    "getKey" => (BuiltIn.GetKey, type.Element!),
                    "removeKey" => (BuiltIn.RemoveKey, type),
                    _ => (BuiltIn.RemoveAt, type),
                };
                return new TCall(operation, [collection.Value, second.Value], returns, Source.Of(call.At));
            }

            case "setKey" or "insertAt" or "setAt" when arity == 3:
            {
                var collection = Visit(call.Args[0], sampled);
                if (collection.IsError)
                {
                    return collection;
                }

                var type = collection.Value.Type;
                var keyed = name == "setKey" && type.Kind is FieldKind.Map or FieldKind.Bag;
                var indexed = name != "setKey" && type.Kind is FieldKind.List or FieldKind.Array;
                if (!keyed && !indexed)
                {
                    var wanted = keyed || name == "setKey" ? "a dictionary or a bag" : "a list or an array";
                    return Result<TExpr>.Fail(Fail($"`{name}` takes {wanted}, and this is a {TypeCatalog.NameOf(type)}.", call.Args[0].At, wanted, TypeCatalog.NameOf(type)));
                }

                var second = CheckArgument(call.Args[1], keyed ? FieldType.String : FieldType.Int);
                if (second.IsError)
                {
                    return second;
                }

                var value = CheckArgument(call.Args[2], type.Element!);
                if (value.IsError)
                {
                    return value;
                }

                return new TCall(name switch { "setKey" => BuiltIn.SetKey, "insertAt" => BuiltIn.InsertAt, _ => BuiltIn.SetAt }, [collection.Value, second.Value, value.Value], type, Source.Of(call.At));
            }

            default:
                // A function of the Ember, called for its value.
                if (_scope is not null && _scope.Functions.TryGetValue(name, out var function))
                {
                    if (arity != function.Parameters.Count)
                    {
                        return Result<TExpr>.Fail(Fail($"The function {name} takes {function.Parameters.Count} argument(s), not {arity}.", call.At, $"{function.Parameters.Count} argument(s)", arity.ToString()));
                    }

                    return ExpressionsOnly && !function.Pure
                        ? Result<TExpr>.Fail(Fail($"The function {name} writes or emits. A signal, an output, a drive, a default or a guard calls only a function that does neither.", call.At, "a function that writes nothing", name))
                        : CallFunction(call, function);
                }

                var builtin = name is "smooth" or "previous" or "delay" or "sample" or "abs" or "floor" or "ceil" or "round" or "sqrt" or "min" or "max" or "clamp" or "lerp" or "now" or "vec" or "color" or "log" or "advance"
                    or "count" or "clear" or "contains" or "indexOf" or "remove" or "add" or "pick" or "removeAt" or "getKey" or "removeKey" or "setKey" or "insertAt" or "setAt";
                return Result<TExpr>.Fail(Fail(builtin && name != "advance"
                    ? $"`{name}` takes {ArgumentsOf(name)} argument(s), not {arity}."
                    : name == "advance"
                        ? "`advance` moves a test's virtual time. It is a when step of a test, not an expression."
                        : $"Nothing named \"{name}\" is called here as an expression: it is not a built-in or a function of this Ember, and an event is emitted as a statement.", call.At, "a built-in or a function of this Ember", Syntax.Print(call)));
        }
    }

    private Result<TExpr> CallFunction(CallExpr call, FunctionSignature function)
    {
        var arguments = new TExpr[call.Args.Count];
        for (var i = 0; i < call.Args.Count; i++)
        {
            var parameter = function.Parameters[i];
            var visited = Visit(call.Args[i], sampled: false);
            if (visited.IsError)
            {
                return Result<TExpr>.Fail(visited.Error!);
            }

            // A typed parameter gives an untyped argument its type; an untyped parameter takes a typed argument's.
            var argument = _scope?.Bind(visited.Value, parameter.Type ?? TypeCatalog.Unknown, Source.Of(call.Args[i].At)) ?? visited.Value;
            if (parameter.Type is null && argument.Type != TypeCatalog.Unknown)
            {
                parameter.Type = argument.Type;
                parameter.BoundAt = argument.At;
            }

            if (parameter.Type is null || argument.Type == TypeCatalog.Unknown)
            {
                if (Inferring)
                {
                    arguments[i] = argument;
                    continue;
                }

                return Result<TExpr>.Fail(Fail($"The type of {function.Name}'s parameter \"{parameter.Name}\" cannot be inferred from its use.", call.Args[i].At, "a typed value", TypeCatalog.NameOf(TypeCatalog.Unknown)));
            }

            if (Convert(argument, parameter.Type) is { } converted)
            {
                arguments[i] = converted;
            }
            else if (argument is TLocal local && _scope?.Rebound(local.Local, parameter.Type, Source.Of(call.Args[i].At), out var conflict) == true && conflict is not null)
            {
                return Result<TExpr>.Fail(conflict);
            }
            else
            {
                return Result<TExpr>.Fail(Fail($"Argument {i + 1} of {function.Name} is a {TypeCatalog.NameOf(argument.Type)}, and \"{parameter.Name}\" is a {TypeCatalog.NameOf(parameter.Type)}.", call.Args[i].At, TypeCatalog.NameOf(parameter.Type), TypeCatalog.NameOf(argument.Type)));
            }
        }

        return new TCallFunction(function.Index, arguments, function.Returns, Source.Of(call.At));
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

        if (Inferring && argument.Value.Type == TypeCatalog.Unknown)
        {
            return new TCall(Enum.Parse<BuiltIn>(call.Name, true), [argument.Value], TypeCatalog.Unknown, Source.Of(call.At));
        }

        return TypeCatalog.IsNumeric(argument.Value.Type)
            ? new TCall(Enum.Parse<BuiltIn>(call.Name, true), [argument.Value], result(argument.Value.Type), Source.Of(call.At))
            : Result<TExpr>.Fail(Fail($"`{call.Name}` takes a number, and this is a {TypeCatalog.NameOf(argument.Value.Type)}.", call.Args[0].At, "a number", TypeCatalog.NameOf(argument.Value.Type)));
    }

    private Result<TExpr> Extremes(CallExpr call, bool sampled, string name)
    {
        // Every argument takes the type of the first, with an Int beside a Float becoming a Float.
        var first = Visit(call.Args[0], sampled);
        if (first.IsError)
        {
            return first;
        }

        if (Inferring && first.Value.Type == TypeCatalog.Unknown)
        {
            return new TCall(BuiltIn.Min, [first.Value], TypeCatalog.Unknown, Source.Of(call.At));
        }

        if (!TypeCatalog.IsNumeric(first.Value.Type))
        {
            return Result<TExpr>.Fail(Fail($"`{name}` takes numbers, and the first is a {TypeCatalog.NameOf(first.Value.Type)}.", call.Args[0].At, "a number", TypeCatalog.NameOf(first.Value.Type)));
        }

        var common = first.Value.Type;
        var arguments = new List<TExpr> { first.Value };
        for (var i = 1; i < call.Args.Count; i++)
        {
            var argument = Visit(call.Args[i], sampled);
            if (argument.IsError)
            {
                return Result<TExpr>.Fail(argument.Error!);
            }

            var bound = _scope?.Bind(argument.Value, common, Source.Of(call.Args[i].At)) ?? argument.Value;
            var converted = Convert(bound, common);
            if (converted is null && common.Kind == FieldKind.Int && bound.Type.Kind == FieldKind.Float)
            {
                arguments = arguments.Select(a => (TExpr)new TConvert(a, FieldType.Float, a.At)).ToList();
                common = FieldType.Float;
                converted = bound;
            }

            if (converted is null)
            {
                return Result<TExpr>.Fail(Fail($"`{name}` takes one kind of number, and argument {i + 1} is a {TypeCatalog.NameOf(bound.Type)} beside a {TypeCatalog.NameOf(common)}.", call.Args[i].At, TypeCatalog.NameOf(common), TypeCatalog.NameOf(bound.Type)));
            }

            arguments.Add(converted);
        }

        return new TCall(name == "min" ? BuiltIn.Min : name == "max" ? BuiltIn.Max : BuiltIn.Clamp, arguments, common, Source.Of(call.At));
    }

    private Result<TExpr> Floats(CallExpr call, bool sampled, BuiltIn builtIn, FieldType result, int count)
    {
        var arguments = new List<TExpr>();
        for (var i = 0; i < count; i++)
        {
            var argument = CheckArgument(call.Args[i], FieldType.Float);
            if (argument.IsError)
            {
                return argument;
            }

            arguments.Add(argument.Value);
        }

        return new TCall(builtIn, arguments, result, Source.Of(call.At));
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
            case TCallFunction function:
                return function with { Arguments = function.Arguments.Select(a => Resample(a, sampled)).ToArray() };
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
        "previous" or "sample" or "abs" or "floor" or "ceil" or "round" or "sqrt" or "count" or "clear" => "one",
        "min" or "max" or "contains" or "indexOf" or "remove" or "add" or "pick" or "removeAt" or "getKey" or "removeKey" => "two",
        "setKey" or "insertAt" or "setAt" => "three",
        "clamp" or "lerp" or "vec" => "three",
        "now" => "no",
        _ => "four",
    };

    private static HearthError Fail(string message, Span at, string expected, string found) =>
        new HearthError(ErrorCode.ValidationFailed, message, TypeCatalog.Where(Source.Of(at)), Source.Of(at)).WithDetail("expected", expected).WithDetail("found", found);
}
