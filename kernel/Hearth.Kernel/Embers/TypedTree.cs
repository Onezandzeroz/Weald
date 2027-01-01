using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using BinaryOp = Hearth.Kindling.Grammar.BinaryOp;
using UnaryOp = Hearth.Kindling.Grammar.UnaryOp;

namespace Hearth.Kernel.Embers;

/// <summary>Where a value of an Ember lives. Params, inputs, outputs and states are fields of its component; a signal is derived.</summary>
public enum ValueKind
{
    Param,
    Input,
    Output,
    State,
    Signal,
}

/// <summary>A named value an Ember's code reads, and where to find it at run time.</summary>
public sealed record Variable(string Name, ValueKind Kind, FieldType Type, int FieldId, int Index, int MaxElements = 0, long MaxBytes = 0);

public enum DelayKind
{
    Smooth,
    Previous,
    Delay,
    Sample,
}

/// <summary>
/// A delay primitive an expression used, lifted out into a node of its own. Its arguments are typed
/// trees the node evaluates to read its input; the node's output is what the expression reads.
/// </summary>
public sealed record DelaySpec(DelayKind Kind, string Name, IReadOnlyList<TExpr> Arguments, FieldType Type, SourceSpan At)
{
    /// <summary>Where the node's output sits in the Ember's frame.</summary>
    public int Index { get; init; }
}

/// <summary>A typed expression: every node knows its type and every name is a variable or a node.</summary>
public abstract record TExpr(FieldType Type, SourceSpan At);

/// <summary>A constant: a number, a string, a colour, a reference, or a compound value.</summary>
public sealed record TConst(Value Value, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>Reads a variable of the Ember. A sampled read adds no dependency: a change in it alone does not re-evaluate the reader.</summary>
public sealed record TLoad(Variable Variable, bool Sampled, SourceSpan At) : TExpr(Variable.Type, At);

/// <summary>Reads a parameter or a named error of the function or handler that is running.</summary>
public sealed record TLocal(Local Local, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>Calls a function of the Ember. A is the function's number among the Ember's functions.</summary>
public sealed record TCallFunction(int Function, IReadOnlyList<TExpr> Arguments, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>Reads the output of one of the Ember's delay nodes.</summary>
public sealed record TDelay(DelaySpec Spec, bool Sampled, SourceSpan At) : TExpr(Spec.Type, At);

/// <summary>A list or array literal whose items are not all constants, so it is built where it is evaluated. One of constants only is a <see cref="TConst"/>.</summary>
public sealed record TListLit(IReadOnlyList<TExpr> Items, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>A dictionary literal whose values are not all constants.</summary>
public sealed record TMapLit(IReadOnlyList<(string Key, TExpr Value)> Entries, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>A member of a value: a component of a vector, a resident's name.</summary>
public sealed record TMember(TExpr Target, string Name, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>A call the VM runs: a built-in that is not a delay primitive.</summary>
public sealed record TCall(BuiltIn BuiltIn, IReadOnlyList<TExpr> Arguments, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>
/// Reads a context value. A use names no type of its own: it takes the type of the place it is written,
/// and is bound to the nearest provider above the Ember's entity when the Ember attaches.
/// </summary>
public sealed record TUse(ContextUse Use, bool Sampled, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>Something outside the Ember, read by a capitalised name and a member: a sibling component's field or a child entity's.</summary>
public sealed record TExternal(string Name, string Member, FieldType Type, SourceSpan At) : TExpr(Type, At);

public sealed record TUnary(UnaryOp Op, TExpr Operand, FieldType Type, SourceSpan At) : TExpr(Type, At);

public sealed record TBinary(BinaryOp Op, TExpr Left, TExpr Right, FieldType Type, SourceSpan At) : TExpr(Type, At);

public sealed record TConditional(TExpr Condition, TExpr Then, TExpr Else, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>An Int where a Float is wanted.</summary>
public sealed record TConvert(TExpr Operand, FieldType Type, SourceSpan At) : TExpr(Type, At);

/// <summary>One thing a typed tree reads: a variable of the Ember, the output of one of its delay nodes, or a context value it uses.</summary>
public sealed record Read(Variable? Variable, DelaySpec? Delay, bool Sampled, ContextUse? Use = null)
{
    /// <summary>A read of a context value, sampled or not.</summary>
    public static Read Of(ContextUse use, bool sampled = false) => new(null, null, sampled, use);
}

public static class Reads
{
    /// <summary>Every read under a tree, in source order, with whether it is sampled. The runtime wires a dependency for each ordinary read.</summary>
    public static IEnumerable<Read> Of(TExpr expr)
    {
        switch (expr)
        {
            case TLoad load:
                yield return new Read(load.Variable, null, load.Sampled);
                break;
            case TUse use:
                yield return Read.Of(use.Use, use.Sampled);
                break;
            case TListLit list:
                foreach (var read in list.Items.SelectMany(Of))
                {
                    yield return read;
                }

                break;
            case TMapLit map:
                foreach (var read in map.Entries.SelectMany(static entry => Of(entry.Value)))
                {
                    yield return read;
                }

                break;
            case TDelay delay:
                yield return new Read(null, delay.Spec, delay.Sampled);
                break;
            case TCallFunction function:
                foreach (var argument in function.Arguments)
                {
                    foreach (var read in Of(argument))
                    {
                        yield return read;
                    }
                }

                break;
            case TMember member:
                foreach (var read in Of(member.Target))
                {
                    yield return read;
                }

                break;
            case TCall call:
                foreach (var argument in call.Arguments)
                {
                    foreach (var read in Of(argument))
                    {
                        yield return read;
                    }
                }

                break;
            case TUnary unary:
                foreach (var read in Of(unary.Operand))
                {
                    yield return read;
                }

                break;
            case TBinary binary:
                foreach (var read in Of(binary.Left).Concat(Of(binary.Right)))
                {
                    yield return read;
                }

                break;
            case TConditional conditional:
                foreach (var read in Of(conditional.Condition).Concat(Of(conditional.Then)).Concat(Of(conditional.Else)))
                {
                    yield return read;
                }

                break;
            case TConvert convert:
                foreach (var read in Of(convert.Operand))
                {
                    yield return read;
                }

                break;
        }
    }

    /// <summary>The distinct reads of a tree, each once.</summary>
    public static IReadOnlyList<Read> Distinct(TExpr expr) => Of(expr).Distinct().ToArray();

    /// <summary>What a tree reads without sampling and without a delay, which is where a cycle can form.</summary>
    public static IEnumerable<Variable> Direct(TExpr expr) => Of(expr).Where(static r => !r.Sampled && r.Delay is null && r.Use is null).Select(static r => r.Variable!);
}

/// <summary>Kindling source positions as the kernel's errors carry them.</summary>
public static class Source
{
    public static SourceSpan Of(Hearth.Kindling.Span at) => new(0, 0, at.Line, at.Column);

    public static Hearth.Kindling.Span Span(SourceSpan at) => new(at.Line, at.Column);
}
