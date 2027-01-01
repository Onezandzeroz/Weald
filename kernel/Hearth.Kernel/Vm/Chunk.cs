using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Vm;

/// <summary>
/// One instruction of the typed stack machine. Operands are statically typed, so each code knows the
/// kinds it reads. <c>A</c> and <c>B</c> carry a constant pool index, a variable, a node, a jump
/// target or a result kind as the code needs.
/// </summary>
public enum OpCode : byte
{
    Nop,

    LoadF,
    LoadI,
    LoadS,
    LoadB,
    LoadNone,
    LoadV,

    /// <summary>Pushes a variable of the frame. A is the variable's index.</summary>
    LoadVar,

    /// <summary>Pushes the output of a reactive node of the Ember. A is the node's index.</summary>
    LoadNode,

    /// <summary>
    /// Pushes a context value the Ember reads. A is the use's index in the frame. A use that is not
    /// bound holds the error of why, which is raised where it is read: nothing reads a value that is not there.
    /// </summary>
    LoadUse,

    /// <summary>Stores the top of the stack into a local of the frame. A is the variable's index.</summary>
    StoreVar,

    IntToFloat,

    /// <summary>Float arithmetic. A is the result's slot kind, which keeps an angle or a duration an angle or a duration.</summary>
    AddF,
    SubF,
    MulF,
    DivF,
    ModF,
    NegF,

    AddI,
    SubI,
    MulI,
    DivI,
    ModI,
    NegI,

    EqF,
    LtF,
    LeF,
    GtF,
    GeF,

    EqI,
    LtI,
    LeI,
    GtI,
    GeI,

    EqB,
    EqS,
    EqRef,
    EqV,

    Not,

    /// <summary>Jumps to A. The conditional ones leave the condition on the stack, which is how and and or short-circuit.</summary>
    Jump,
    JumpIfFalse,
    JumpIfTrue,

    Pop,

    /// <summary>Pushes one component of a vector, quaternion or colour as a float. A is the component, from zero.</summary>
    MemberF,

    /// <summary>Calls a built-in. A is the built-in's number and B is how many arguments it takes off the stack.</summary>
    CallBuiltin,

    /// <summary>Pushes a local of the running frame: a parameter, or a caught error. A is the local's number.</summary>
    LocalGet,

    /// <summary>Stores the top of the stack into a local. A is the local's number.</summary>
    LocalSet,

    /// <summary>Calls a function of the Ember. A is its number among the Ember's functions and B is how many arguments it takes.</summary>
    Call,

    /// <summary>Emits one of the Ember's events. A is the port's number and B is how many arguments it carries.</summary>
    Emit,

    /// <summary>From here to the matching TryPop, an error jumps to A with itself on the stack.</summary>
    TryPush,

    TryPop,

    /// <summary>Replaces a value with one of its string members: A is 0 for a resident's name, 1 for an error's code, 2 for its message.</summary>
    MemberS,

    /// <summary>Ends the chunk. A is 1 when a result is on the stack and 0 otherwise. In a function it hands the result to its caller.</summary>
    Return,
}

/// <summary>The built-ins the VM runs itself. Their numbers are part of the compiled code.</summary>
public enum BuiltIn : byte
{
    Abs,
    Floor,
    Ceil,
    Round,
    Sqrt,
    Min,
    Max,
    Clamp,
    Lerp,
    Now,
    Vec,
    Color,
    Log,
    Advance,

    /// <summary>Joins two strings.</summary>
    Concat,

    /// <summary>Builds a list, an array or a dictionary from B items on the stack. The dictionary form takes B key and value pairs.</summary>
    MakeList,
    MakeArray,
    MakeMap,

    /// <summary>The collection operations. Each reads its collection first and gives a new collection where it changes one.</summary>
    Count,
    Contains,
    Pick,
    GetKey,
    SetKey,
    IndexOf,
    Add,
    InsertAt,
    SetAt,
    RemoveAt,
    Remove,
    RemoveKey,
    Clear,
}

public readonly record struct Instruction(OpCode Code, int A, int B);

/// <summary>
/// A compiled program: instructions with the source span of each, its constant pools, and the deepest
/// its stack grows. A chunk is built once per Ember text and shared by every instance of the Ember.
/// </summary>
public sealed class Chunk
{
    public required string Name { get; init; }

    public required Instruction[] Code { get; init; }

    /// <summary>The source position of each instruction, for errors and the debugger.</summary>
    public required SourceSpan[] Spans { get; init; }

    public required int MaxStack { get; init; }

    /// <summary>How many locals a run of this chunk keeps: its parameters and the errors its recover blocks catch.</summary>
    public required int Locals { get; init; }

    public required IReadOnlyList<double> Floats { get; init; }

    public required IReadOnlyList<long> Ints { get; init; }

    public required IReadOnlyList<string> Strings { get; init; }

    public required IReadOnlyList<Value> Values { get; init; }

    public int Length => Code.Length;
}

/// <summary>
/// What an Ember's code does to the world outside its own values. The runtime of the attached Ember
/// is its host; a chunk that needs no host runs without one.
/// </summary>
public interface IEmberHost
{
    /// <summary>A line in the host's log and the chronicle.</summary>
    void Log(string message);

    /// <summary>The display name of a resident of the session.</summary>
    string NameOf(ElementId resident);

    /// <summary>Emits one of the Ember's events with its arguments.</summary>
    void Emit(int port, ReadOnlySpan<Slot> arguments);

    /// <summary>
    /// An id no other writer mints, for an item added to a bag. The Ember's own count makes its ids
    /// repeat exactly on replay; a host with none of its own mints a random one.
    /// </summary>
    string MintId() => Guid.NewGuid().ToString("N");
}

/// <summary>
/// The mutable state one Ember instance runs its chunks against: its variables, the outputs of its
/// reactive nodes, its functions, the host it acts through, and the session's clock.
/// </summary>
public sealed class Frame
{
    public required Slot[] Variables { get; init; }

    public required Slot[] Nodes { get; init; }

    /// <summary>The Ember's functions, in the order compiled code calls them by number.</summary>
    public required IReadOnlyList<Chunk> Functions { get; init; }

    /// <summary>By a variable's index: the most items a collection variable may hold, or zero for no budget. Null where no variable has one.</summary>
    public int[]? MaxElements { get; init; }

    /// <summary>The runtime of the attached Ember. Null for a chunk that logs nothing, names nobody and emits nothing.</summary>
    public IEmberHost? Host { get; init; }

    /// <summary>The name of the Ember the chunks belong to, which an error names when the position alone does not say.</summary>
    public string Owner { get; init; } = string.Empty;

    /// <summary>The virtual time of the current tick, in seconds since the session started.</summary>
    public double Now { get; set; }

    public ulong Tick { get; set; }
}

/// <summary>Builds a chunk. The compiler emits instructions and patches jumps by index.</summary>
public sealed class ChunkBuilder
{
    private readonly List<Instruction> _code = [];

    private readonly List<SourceSpan> _spans = [];

    private readonly List<double> _floats = [];

    private readonly List<long> _ints = [];

    private readonly List<string> _strings = [];

    private readonly List<Value> _values = [];

    private int _depth;

    private int _maxDepth;

    /// <summary>How many locals a run of the chunk keeps. The compiler sets it from the body it checked.</summary>
    public int Locals { get; set; }

    /// <summary>How deep the stack stands above the chunk's locals. A compiler sets it where a jump lands, so branches count exactly.</summary>
    public int Depth { get => _depth; set => _depth = value; }

    public int Position => _code.Count;

    public int Float(double value)
    {
        var at = _floats.IndexOf(value);
        if (at < 0)
        {
            at = _floats.Count;
            _floats.Add(value);
        }

        return at;
    }

    public int Int(long value)
    {
        var at = _ints.IndexOf(value);
        if (at < 0)
        {
            at = _ints.Count;
            _ints.Add(value);
        }

        return at;
    }

    public int String(string value)
    {
        var at = _strings.IndexOf(value);
        if (at < 0)
        {
            at = _strings.Count;
            _strings.Add(value);
        }

        return at;
    }

    public int Value(Value value)
    {
        var at = _values.FindIndex(v => v.Equals(value));
        if (at < 0)
        {
            at = _values.Count;
            _values.Add(value);
        }

        return at;
    }

    /// <summary>Emits an instruction that pushes one value.</summary>
    public void Push(OpCode code, int a, int b, SourceSpan at)
    {
        Emit(code, a, b, at);
        _depth++;
        _maxDepth = Math.Max(_maxDepth, _depth);
    }

    /// <summary>Emits an instruction that reads <paramref name="pops"/> values and pushes <paramref name="pushes"/>.</summary>
    public void Op(OpCode code, int a, int b, SourceSpan at, int pops, int pushes = 1)
    {
        Emit(code, a, b, at);
        _depth = _depth - pops + pushes;
    }

    public void Emit(OpCode code, int a, int b, SourceSpan at)
    {
        _code.Add(new Instruction(code, a, b));
        _spans.Add(at);
    }

    /// <summary>Emits a jump whose target is not known yet and returns where to patch it.</summary>
    public int Jump(OpCode code, SourceSpan at)
    {
        var jump = _code.Count;
        Emit(code, -1, 0, at);
        return jump;
    }

    /// <summary>Points a jump at the next instruction to be emitted.</summary>
    public void Patch(int jump)
    {
        _code[jump] = _code[jump] with { A = _code.Count };
    }

    public Chunk Finish(string name) => new()
    {
        Name = name,
        Code = [.. _code],
        Spans = [.. _spans],
        MaxStack = Math.Max(1, _maxDepth + 1),
        Locals = Locals,
        Floats = _floats.ToArray(),
        Ints = _ints.ToArray(),
        Strings = _strings.ToArray(),
        Values = _values.ToArray(),
    };
}
