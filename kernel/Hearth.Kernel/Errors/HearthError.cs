namespace Hearth.Kernel.Errors;

/// <summary>
/// Every failure the kernel expects a caller to handle. A failure without one of these codes,
/// a location and a message is a kernel bug (charter commitment 5, nothing fails silently).
/// </summary>
public enum ErrorCode
{
    /// <summary>A value or structure failed its schema. The path names the field.</summary>
    ValidationFailed,

    /// <summary>A call lacks a scope. The payload names the scope and the refusing source.</summary>
    PermissionDenied,

    /// <summary>The target uses a schema this build does not know, so it takes no part in simulation.</summary>
    Dormant,

    /// <summary>The named element does not exist.</summary>
    NotFound,

    /// <summary>Two opinions compete and the stronger one won, or a promotion found competing edits.</summary>
    Conflict,

    /// <summary>A schema breaks the meta-schema or the field-ID discipline.</summary>
    SchemaViolation,

    /// <summary>A removal was refused because a relation with the error rule points at the target.</summary>
    RelationBlocksRemoval,

    /// <summary>A signal cycle has no delay edge to break it.</summary>
    CycleDetected,

    /// <summary>A use has no provider above it: no ancestor provides the name, or a closed scope ends the walk first.</summary>
    ContextMissing,

    /// <summary>An Ember spent its instruction budget for the tick.</summary>
    FuelExhausted,

    /// <summary>A tick re-entered intake more times than the cap allows.</summary>
    IterationCapExceeded,

    /// <summary>A resident spent its budget. The reset time is in the payload.</summary>
    BudgetExceeded,

    /// <summary>A resident called too fast. The retry delay is in the payload.</summary>
    RateLimited,

    /// <summary>A sequence number is no longer retained.</summary>
    Gone,

    /// <summary>Content marked untrusted sat in a privileged position.</summary>
    UntrustedInput,

    /// <summary>A signal or handler written in C# raised. The Ember VM returns typed errors instead; this covers the delegates that stand in for it.</summary>
    ExecutionError,

    /// <summary>Bytes or text did not parse.</summary>
    FormatError,

    /// <summary>A record's content hash does not match its body.</summary>
    HashMismatch,

    /// <summary>A record declares an engine range this build is outside of.</summary>
    EngineRangeRejected,

    /// <summary>A token or key did not prove control of the resident.</summary>
    AuthenticationFailed,

    /// <summary>A packet is shorter than its header, has an unknown version, or counts more than it carries.</summary>
    MalformedPacket,

    /// <summary>A requested feature belongs to a later phase.</summary>
    NotImplementedYet,
}

/// <summary>A location inside text, for errors raised while parsing or compiling.</summary>
public readonly record struct SourceSpan(int Offset, int Length, int Line, int Column);

/// <summary>A typed failure. Returned, never thrown: throwing is for programmer errors only.</summary>
public sealed class HearthError
{
    public HearthError(
        ErrorCode code,
        string message,
        string? path = null,
        SourceSpan? span = null,
        IReadOnlyDictionary<string, string>? details = null)
    {
        Code = code;
        Message = message;
        Path = path;
        Span = span;
        Details = details ?? new Dictionary<string, string>();
    }

    public ErrorCode Code { get; }

    public string Message { get; }

    /// <summary>The field path or element the error is about, such as <c>Bold Kite/position</c>.</summary>
    public string? Path { get; }

    public SourceSpan? Span { get; }

    /// <summary>Machine-readable extras: the missing scope, the refusing source, the expected type.</summary>
    public IReadOnlyDictionary<string, string> Details { get; }

    public string this[string key] => Details.TryGetValue(key, out var value) ? value : string.Empty;

    public HearthError WithDetail(string key, string value)
    {
        var details = new Dictionary<string, string>(Details) { [key] = value };
        return new HearthError(Code, Message, Path, Span, details);
    }

    /// <summary>Gives the error a path. A path already present is kept and made relative to the new one, so nested readers can add their prefix.</summary>
    public HearthError At(string path) => new(Code, Message, Path is null ? path : path + Path, Span, Details);

    public override string ToString()
    {
        var text = $"[{Code}] {Message}";
        if (Path is not null)
        {
            text += $" at {Path}";
        }

        if (Span is { } span)
        {
            text += $" (line {span.Line}, column {span.Column})";
        }

        return Details.Count == 0 ? text : text + " " + string.Join(", ", Details.Select(pair => $"{pair.Key}={pair.Value}"));
    }
}
