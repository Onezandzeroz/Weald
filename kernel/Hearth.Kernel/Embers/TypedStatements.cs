using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Kindling.Grammar;

namespace Hearth.Kernel.Embers;

/// <summary>
/// A parameter or a named error of the function or handler being checked. Its type is null while the
/// checker is still inferring it, and is then fixed.
/// </summary>
public sealed class Local(string name, int index)
{
    public string Name { get; } = name;

    public int Index { get; } = index;

    public FieldType? Type { get; set; }

    public SourceSpan? BoundAt { get; set; }
}

/// <summary>
/// A use of a context value in an Ember. A use names no type of its own: it takes the type of the
/// place it is written, found the way a parameter's is, and <see cref="Index"/> is where the bound
/// value sits in the Ember's frame, after its variables.
/// </summary>
public sealed class ContextUse(string name, SourceSpan at, int index)
{
    public string Name { get; } = name;

    /// <summary>Where the Ember first uses it, for the error when nothing shows its type.</summary>
    public SourceSpan At { get; } = at;

    public int Index { get; } = index;

    public FieldType? Type { get; set; }

    public SourceSpan? BoundAt { get; set; }
}

/// <summary>
/// A function of the Ember as the checker sees it: its parameters by name, and the type a return
/// statement gives, which is <see cref="TypeCatalog.Nothing"/> when none does. The checker fills the
/// types in as it finds them.
/// </summary>
public sealed class FunctionSignature(string name, IReadOnlyList<Local> parameters, SourceSpan at)
{
    public string Name { get; } = name;

    public IReadOnlyList<Local> Parameters { get; } = parameters;

    /// <summary>The type a return statement gives: Unknown until the checker has seen one, Nothing when none does.</summary>
    public FieldType Returns { get; set; } = TypeCatalog.Unknown;

    /// <summary>True when the function writes nothing and emits nothing, counting the functions it calls. A signal may call only a pure function.</summary>
    public bool Pure { get; set; } = true;

    /// <summary>The function's number among the Ember's functions, which is how compiled code calls it.</summary>
    public int Index { get; init; }

    public SourceSpan At { get; } = at;
}

/// <summary>
/// A handler as the checker sees it: the event it listens to, its parameter once its body shows the
/// type, and where it sits. The event is a sibling component's, by the schema's short name, or one of
/// the Ember's own when <see cref="Type"/> is null.
/// </summary>
public sealed class HandlerSignature(string source, Local? parameter, bool guarded, SourceSpan at)
{
    private readonly string _source = source;

    public string Source => _source;

    /// <summary>The name before the dot, or null for one of the Ember's own events.</summary>
    public string? Type { get; } = source.Contains('.', StringComparison.Ordinal) ? source[..source.IndexOf('.', StringComparison.Ordinal)] : null;

    /// <summary>The event's name: after the dot, or the whole source for an own event.</summary>
    public string Member { get; } = source.Contains('.', StringComparison.Ordinal) ? source[(source.IndexOf('.', StringComparison.Ordinal) + 1)..] : source;

    public Local? Parameter { get; } = parameter;

    public bool Guarded { get; } = guarded;

    public SourceSpan At { get; } = at;
}

/// <summary>A typed statement.</summary>
public abstract record TStmt(SourceSpan At);

/// <summary>Where a write lands: a variable of the Ember (a state, an output or status) or a local.</summary>
public sealed record WriteTarget(Variable? Variable, int? Local, FieldType Type);

/// <summary>Writes a state, an output, status, or a local.</summary>
public sealed record TWrite(WriteTarget Target, TExpr Value, SourceSpan At) : TStmt(At);

/// <summary>A call whose value is dropped: <c>log(who)</c>, or a function that returns nothing.</summary>
public sealed record TCallStatement(TExpr Call, SourceSpan At) : TStmt(At);

/// <summary>Emits one of the Ember's own events.</summary>
public sealed record TEmit(int Port, IReadOnlyList<TExpr> Arguments, SourceSpan At) : TStmt(At);

public sealed record TIf(TExpr Condition, IReadOnlyList<TStmt> Then, IReadOnlyList<TStmt> Else, SourceSpan At) : TStmt(At);

public sealed record TWhile(TExpr Condition, IReadOnlyList<TStmt> Body, SourceSpan At) : TStmt(At);

/// <summary>Runs a body; an error it raises is caught and handed to the recover block as a local.</summary>
public sealed record TTry(IReadOnlyList<TStmt> Body, int ErrorLocal, IReadOnlyList<TStmt> Recover, SourceSpan At) : TStmt(At);

public sealed record TReturn(TExpr? Value, SourceSpan At) : TStmt(At);

/// <summary>Statements in their own braces, as a block in the middle of a body.</summary>
public sealed record TBlock(IReadOnlyList<TStmt> Body, SourceSpan At) : TStmt(At);

public sealed record TBreak(SourceSpan At) : TStmt(At);

public sealed record TContinue(SourceSpan At) : TStmt(At);

/// <summary>A compiled function of an Ember: its chunk, and the signature it was checked with. A function that writes nothing and emits nothing is pure, which a signal may call.</summary>
public sealed record CompiledFunction(FunctionSignature Signature, Chunk Chunk, int Locals, SourceSpan At)
{
    /// <summary>True when the function writes nothing and emits nothing, counting the functions it calls.</summary>
    public bool Pure => Signature.Pure;

    /// <summary>True when the function returns nothing, so a call to it is a statement.</summary>
    public bool ReturnsNothing => Signature.Returns == TypeCatalog.Nothing;
}

/// <summary>A compiled handler: what it listens to, its parameter and the type it was bound to, and its guard and body as chunks.</summary>
public sealed record CompiledHandler(HandlerSignature Signature, Chunk? Guard, Chunk Body, int Locals, SourceSpan At);

/// <summary>A compiled expression and what it reads, so the runtime can refresh its inputs first.</summary>
public sealed record CompiledExpression(Chunk Chunk, IReadOnlyList<Read> Reads);

/// <summary>
/// A context value the Ember provides to what hangs under its entity: a derived value, posted to the
/// entity as a provide whenever it changes, the way an output is written to its field.
/// </summary>
public sealed record CompiledProvide(string Name, FieldType Type, Chunk Chunk, IReadOnlyList<Read> Reads, SourceSpan At);

/// <summary>An event a test expects the Ember to have emitted since its last when step, with the arguments it carries.</summary>
public sealed record ExpectedEmission(string Event, IReadOnlyList<CompiledExpression> Arguments);

/// <summary>A typed step of a test. Every expression of a step reads the test's fixtures as its chunk's locals.</summary>
public abstract record TStep(SourceSpan At);

/// <summary>
/// Sets params, inputs and states of a fresh instance of the Ember, and provides context values on
/// its entity under dotted names, as an ancestor would.
/// </summary>
public sealed record TGiven(IReadOnlyList<(Variable Variable, CompiledExpression Value)> Settings, IReadOnlyList<(string Name, CompiledExpression Value)> Provides, SourceSpan At) : TStep(At);

/// <summary>Fires an event with arguments: a sibling component's by its short name, or one of the Ember's own when <see cref="Type"/> is null.</summary>
public sealed record TFire(string? Type, string Event, IReadOnlyList<CompiledExpression> Arguments, SourceSpan At) : TStep(At);

/// <summary>Calls one of the Ember's functions, by its number among them.</summary>
public sealed record TCallStep(int Function, IReadOnlyList<CompiledExpression> Arguments, SourceSpan At) : TStep(At);

/// <summary>Runs the tick loop for a duration of virtual time.</summary>
public sealed record TAdvance(int Ticks, SourceSpan At) : TStep(At);

/// <summary>Holds expressions that must be true, and events that must have been emitted.</summary>
public sealed record TExpect(IReadOnlyList<CompiledExpression> Conditions, IReadOnlyList<ExpectedEmission> Emissions, SourceSpan At) : TStep(At);

/// <summary>
/// A test as compiled: its steps, and the fixtures it names. A fixture's expression reads it as the
/// chunk's locals, so the runner passes the fixtures it created as a chunk's arguments.
/// </summary>
public sealed record CompiledTest(string Name, IReadOnlyList<TStep> Steps, IReadOnlyList<Local> Fixtures, SourceSpan At);
