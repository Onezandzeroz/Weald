namespace Hearth.Kindling;

/// <summary>Where a declaration came from, so an error or an inspector can point at it.</summary>
public readonly record struct Span(int Line, int Column);

/// <summary>The replication class a state declares. The default, local, replicates nothing.</summary>
public enum SyncClass
{
    Local,
    Owner,
    Keeper,
    Stream,
}

/// <summary>How a value enters an Ember: set per instance, bound by the parent, written by the Ember, or kept.</summary>
public enum PortKind
{
    Param,
    Input,
    Output,
    State,
    Signal,
}

/// <summary>
/// One typed value of an Ember. The default is kept as source text for the printer and compiled from
/// <see cref="TextAt"/>, which is where it starts in the source.
/// </summary>
/// <summary>The budget a collection declares: the most items it may hold and the most bytes it may take. A null is no limit of that kind.</summary>
public sealed record Budget(int? MaxElements, long? MaxBytes);

public sealed record ValueDecl(PortKind Kind, string Name, string Type, string? Default, SyncClass? Sync, Span At, Budget? Budget = null)
{
    public Span? TextAt { get; init; }
}

/// <summary>A context value the Ember's entity provides to what hangs under it. The name is dotted; the default is compiled from <see cref="TextAt"/>.</summary>
public sealed record ProvideDecl(string Name, string Type, string Default, Span At)
{
    public Span? TextAt { get; init; }
}

/// <summary>An event the Ember raises, with `name: Type` parameters.</summary>
public sealed record EventDecl(string Name, IReadOnlyList<string> Params, Span At);

/// <summary>A declaration that this Ember writes one property. The only way logic writes a property.</summary>
public sealed record DriveDecl(string Target, string Expression, Span At)
{
    public Span ExpressionAt { get; init; }
}

/// <summary>Where a body sits in the source, so a fault in it names the line and column the author sees.</summary>
/// <remarks>The first line starts at <see cref="FirstColumn"/>; the lines are kept as written, indentation included.</remarks>
public sealed record BodySource(int FirstLine, int FirstColumn, string Text);

/// <summary>A handler: a source event, an optional guard, and a body kept verbatim.</summary>
public sealed record HandlerDecl(string Source, string? Parameter, string? Guard, string Body, Span At)
{
    public Span? GuardAt { get; init; }

    public BodySource? Origin { get; init; }
}

/// <summary>A function local to the Ember.</summary>
public sealed record FunctionDecl(string Name, IReadOnlyList<string> Params, string Body, Span At)
{
    public BodySource? Origin { get; init; }
}

/// <summary>A fixture: its given, when and expect lines, kept verbatim.</summary>
public sealed record TestDecl(string Name, IReadOnlyList<string> Lines, Span At)
{
    public BodySource? Origin { get; init; }
}

/// <summary>A Chisel script block whose parameters are Kindling values. Kept verbatim in Phase 0.</summary>
public sealed record ShapeDecl(IReadOnlyList<string> Params, IReadOnlyList<string> Lines, Span At);

/// <summary>A comment attached to the declaration that follows it. Annotations are data: synced and diffable.</summary>
public sealed record Comment(string Text, Span At);

/// <summary>An Ember as structure: every typed name it declares. Expressions and bodies are verbatim.</summary>
public sealed record Ember(string Name, string Pack, string SchemaName, Span At)
{
    public List<string> Needs { get; } = [];

    public List<string> Implements { get; } = [];

    public List<ValueDecl> Params { get; } = [];

    public List<ValueDecl> Inputs { get; } = [];

    public List<ValueDecl> Outputs { get; } = [];

    public List<EventDecl> Events { get; } = [];

    public List<ProvideDecl> Provides { get; } = [];

    public List<ValueDecl> States { get; } = [];

    public List<ValueDecl> Signals { get; } = [];

    public List<DriveDecl> Drives { get; } = [];

    public List<HandlerDecl> Handlers { get; } = [];

    public List<FunctionDecl> Functions { get; } = [];

    public List<TestDecl> Tests { get; } = [];

    public List<ShapeDecl> Shapes { get; } = [];

    /// <summary>Comments keyed by the declaration's name, in source order.</summary>
    public List<(string? Declaration, Comment Comment)> Comments { get; } = [];

    public IEnumerable<string> AllNames() =>
        Params.Select(static v => v.Name).Concat(Inputs.Select(static v => v.Name)).Concat(Outputs.Select(static v => v.Name))
            .Concat(States.Select(static v => v.Name)).Concat(Signals.Select(static v => v.Name)).Concat(Events.Select(static e => e.Name))
            .Concat(Functions.Select(static f => f.Name)).Concat(Provides.Select(static p => p.Name));
}

/// <summary>A parsed Kindling file.</summary>
public sealed record Pack(string Name, IReadOnlyList<Ember> Embers);

/// <summary>A typed parse error. Never an exception for bad input.</summary>
public sealed record KindlingError(string Message, Span At, string? Expected, string? Found)
{
    public string Path => $"line:{At.Line} column:{At.Column}";

    public override string ToString() => $"[ValidationFailed] {Message} at {Path}";
}

public static class Keywords
{
    public static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "ember", "pack", "param", "input", "output", "event", "state", "signal", "drive", "on", "fun", "test", "shape",
        "needs", "implements", "sync", "when", "given", "expect", "recover", "true", "false", "none", "if", "then", "else",
        "and", "or", "not", "use", "while", "foreach", "in", "break", "continue", "try", "return", "provide", "var",
    };
}
