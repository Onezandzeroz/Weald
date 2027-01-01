using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Vm;

/// <summary>A fault inside the VM: a typed error, which a recover block may catch.</summary>
internal sealed class VmFault(HearthError error) : Exception(error.Message)
{
    public HearthError Error { get; } = error;
}

/// <summary>
/// The typed stack machine. It runs one chunk against a frame and returns a result: a slot, or a typed
/// error carrying the source position of the instruction that failed. Fuel is spent from the caller's budget,
/// which one Ember shares across its chunks in a tick. A function call opens a frame of its own with its
/// locals; an error raised under a try jumps to its recover with the error as a local. Fuel that runs
/// out is not caught: an Ember that spent its budget stops. It holds no state between runs except its
/// stack, so a program that does not build compound values allocates nothing.
/// </summary>
public sealed class Vm
{
    /// <summary>How deep function calls may nest. Fuel bounds the work; this bounds the stack.</summary>
    public const int MaxDepth = 64;

    private Slot[] _stack = new Slot[64];

    private readonly List<Call> _calls = [];

    private readonly List<Recovery> _recoveries = [];

    // The run's state. It lives on the machine so that recovering from a fault resumes where the recover block starts.
    private Chunk _chunk = null!;

    private Instruction[] _code = null!;

    private SourceSpan[] _spans = null!;

    private int _pc;

    private int _sp;

    private int _localsBase;

    private readonly record struct Call(Chunk Chunk, int Pc, int LocalsBase);

    private readonly record struct Recovery(Chunk Chunk, int Pc, int Sp, int Depth);

    /// <summary>
    /// Runs a chunk. The arguments become its first locals: the chunk's parameters, in order. A chunk
    /// given more arguments than it has parameters is a caller's mistake, which is a typed error too.
    /// </summary>
    public Result<Slot> Run(Chunk chunk, Frame frame, ref Fuel fuel, ReadOnlySpan<Slot> arguments = default)
    {
        if (arguments.Length > chunk.Locals)
        {
            return Result<Slot>.Fail(new HearthError(ErrorCode.ExecutionError, $"{chunk.Name} was given {arguments.Length} argument(s) for {chunk.Locals} parameter(s)."));
        }

        var needed = chunk.Locals + chunk.MaxStack + 4;
        if (_stack.Length < needed)
        {
            Grow(needed, 0);
        }

        _calls.Clear();
        _recoveries.Clear();
        arguments.CopyTo(_stack);
        Array.Clear(_stack, arguments.Length, chunk.Locals - arguments.Length);
        _sp = chunk.Locals;
        _localsBase = 0;
        _calls.Add(new Call(chunk, 0, 0));
        Enter(chunk, 0);

        while (true)
        {
            try
            {
                return Loop(frame, ref fuel);
            }
            catch (VmFault fault)
            {
                // The innermost recover takes the error, across as many calls as it takes to reach it.
                if (!Unwind(fault.Error))
                {
                    return Result<Slot>.Fail(fault.Error);
                }
            }
            catch (HearthException exception)
            {
                // Fuel that ran out is not a fault a body recovers from: the Ember stops here, at the instruction.
                var at = _spans[Math.Max(0, _pc - 1)];
                return Result<Slot>.Fail(new HearthError(exception.Error.Code, exception.Error.Message, Where(at), at, exception.Error.Details));
            }
            catch (IndexOutOfRangeException)
            {
                // A stack or frame index out of range is a compiler bug. It is still a typed error, at the instruction.
                var at = _spans[Math.Max(0, _pc - 1)];
                return Result<Slot>.Fail(new HearthError(ErrorCode.ExecutionError, "The VM read outside its frame.", Where(at), at));
            }
        }
    }

    private void Grow(int needed, int live)
    {
        var larger = new Slot[Math.Max(needed, _stack.Length * 2)];
        Array.Copy(_stack, larger, Math.Min(live, _stack.Length));
        _stack = larger;
    }

    private void Enter(Chunk chunk, int pc)
    {
        _chunk = chunk;
        _code = chunk.Code;
        _spans = chunk.Spans;
        _pc = pc;
    }

    /// <summary>Hands an error to the recover block that waits for it. False when nothing catches it.</summary>
    private bool Unwind(HearthError error)
    {
        if (_recoveries.Count == 0)
        {
            return false;
        }

        var recovery = _recoveries[^1];
        _recoveries.RemoveAt(_recoveries.Count - 1);
        if (_calls.Count > recovery.Depth)
        {
            _calls.RemoveRange(recovery.Depth, _calls.Count - recovery.Depth);
        }

        _localsBase = _calls[^1].LocalsBase;
        _sp = recovery.Sp;
        Enter(recovery.Chunk, recovery.Pc);
        _stack[_sp++] = Slot.Of(error);
        return true;
    }

    private Result<Slot> Loop(Frame frame, ref Fuel fuel)
    {
        var stack = _stack;
        var code = _code;
        var spans = _spans;
        var sp = _sp;
        while (true)
        {
            var instruction = code[_pc];
            var at = spans[_pc];
            _pc++;
            fuel.Spend(1, frame.Owner.Length == 0 ? _chunk.Name : frame.Owner);
            switch (instruction.Code)
            {
                case OpCode.LoadF:
                    stack[sp++] = Slot.Float(_chunk.Floats[instruction.A]);
                    break;
                case OpCode.LoadI:
                    stack[sp++] = Slot.Of(_chunk.Ints[instruction.A]);
                    break;
                case OpCode.LoadS:
                    stack[sp++] = Slot.Of(_chunk.Strings[instruction.A]);
                    break;
                case OpCode.LoadB:
                    stack[sp++] = Slot.Of(instruction.A != 0);
                    break;
                case OpCode.LoadNone:
                    stack[sp++] = Slot.None;
                    break;
                case OpCode.LoadV:
                    stack[sp++] = Slot.Of(_chunk.Values[instruction.A]);
                    break;
                case OpCode.LoadVar:
                    stack[sp++] = frame.Variables[instruction.A];
                    break;
                case OpCode.LoadNode:
                    stack[sp++] = frame.Nodes[instruction.A];
                    break;
                case OpCode.LoadUse:
                {
                    // A use that is not bound holds the error of why, which is raised where it is read and may be recovered.
                    var slot = frame.Variables[instruction.A];
                    if (slot.Kind == SlotKind.Error)
                    {
                        throw new VmFault((HearthError)slot.O!);
                    }

                    stack[sp++] = slot;
                    break;
                }

                case OpCode.StoreVar:
                {
                    var stored = stack[--sp];

                    // A collection variable is budgeted: a write over its budget stops here, before anything is written.
                    if (frame.MaxElements is { } limits && instruction.A < limits.Length && limits[instruction.A] > 0 && stored.O is Value storedValue && ValueChecks.Count(storedValue) is { } held && held > limits[instruction.A])
                    {
                        throw new VmFault(new HearthError(ErrorCode.BudgetExceeded, $"A write holds {held} item(s), over this collection's budget of {limits[instruction.A]}.", Where(at), at)
                            .WithDetail("budget", limits[instruction.A].ToString()).WithDetail("actual", held.ToString()).WithDetail("unit", "elements"));
                    }

                    frame.Variables[instruction.A] = stored;
                    break;
                }

                case OpCode.IntToFloat:
                    stack[sp - 1] = Slot.Float(stack[sp - 1].I);
                    break;

                case OpCode.AddF:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    stack[sp++] = Slot.Number((SlotKind)instruction.A, l.F + r.F);
                    break;
                }

                case OpCode.SubF:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    stack[sp++] = Slot.Number((SlotKind)instruction.A, l.F - r.F);
                    break;
                }

                case OpCode.MulF:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    stack[sp++] = Slot.Number((SlotKind)instruction.A, l.F * r.F);
                    break;
                }

                case OpCode.DivF:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    if (r.F == 0.0)
                    {
                        _sp = sp;
                        throw new VmFault(Failed(at, "Division by zero."));
                    }

                    stack[sp++] = Slot.Number((SlotKind)instruction.A, l.F / r.F);
                    break;
                }

                case OpCode.ModF:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    if (r.F == 0.0)
                    {
                        _sp = sp;
                        throw new VmFault(Failed(at, "Remainder by zero."));
                    }

                    stack[sp++] = Slot.Number((SlotKind)instruction.A, l.F % r.F);
                    break;
                }

                case OpCode.NegF:
                    stack[sp - 1] = Slot.Number(stack[sp - 1].Kind, -stack[sp - 1].F);
                    break;

                case OpCode.AddI:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    stack[sp++] = Slot.Of(unchecked(l.I + r.I));
                    break;
                }

                case OpCode.SubI:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    stack[sp++] = Slot.Of(unchecked(l.I - r.I));
                    break;
                }

                case OpCode.MulI:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    stack[sp++] = Slot.Of(unchecked(l.I * r.I));
                    break;
                }

                case OpCode.DivI:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    if (r.I == 0 || (l.I == long.MinValue && r.I == -1))
                    {
                        _sp = sp;
                        throw new VmFault(Failed(at, "Division by zero."));
                    }

                    stack[sp++] = Slot.Of(l.I / r.I);
                    break;
                }

                case OpCode.ModI:
                {
                    var r = stack[--sp];
                    var l = stack[--sp];
                    if (r.I == 0 || (l.I == long.MinValue && r.I == -1))
                    {
                        _sp = sp;
                        throw new VmFault(Failed(at, "Remainder by zero."));
                    }

                    stack[sp++] = Slot.Of(l.I % r.I);
                    break;
                }

                case OpCode.NegI:
                    stack[sp - 1] = Slot.Of(unchecked(-stack[sp - 1].I));
                    break;

                case OpCode.EqF:
                    var eqR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].F == eqR.F);
                    break;
                case OpCode.LtF:
                    var ltR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].F < ltR.F);
                    break;
                case OpCode.LeF:
                    var leR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].F <= leR.F);
                    break;
                case OpCode.GtF:
                    var gtR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].F > gtR.F);
                    break;
                case OpCode.GeF:
                    var geR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].F >= geR.F);
                    break;

                case OpCode.EqI:
                    var eqIR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].I == eqIR.I);
                    break;
                case OpCode.LtI:
                    var ltIR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].I < ltIR.I);
                    break;
                case OpCode.LeI:
                    var leIR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].I <= leIR.I);
                    break;
                case OpCode.GtI:
                    var gtIR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].I > gtIR.I);
                    break;
                case OpCode.GeI:
                    var geIR = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].I >= geIR.I);
                    break;

                case OpCode.EqB:
                    var eqB = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].AsBool == eqB.AsBool);
                    break;
                case OpCode.EqS:
                    var eqS = stack[--sp];
                    stack[sp - 1] = Slot.Of(string.Equals(stack[sp - 1].AsString, eqS.AsString, StringComparison.Ordinal));
                    break;
                case OpCode.EqRef:
                    var eqRef = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].Upper == eqRef.Upper && stack[sp - 1].Lower == eqRef.Lower);
                    break;
                case OpCode.EqV:
                    var eqV = stack[--sp];
                    stack[sp - 1] = Slot.Of(stack[sp - 1].O?.Equals(eqV.O) == true);
                    break;

                case OpCode.Not:
                    stack[sp - 1] = Slot.Of(!stack[sp - 1].AsBool);
                    break;

                case OpCode.Jump:
                    _pc = instruction.A;
                    break;
                case OpCode.JumpIfFalse:
                    if (!stack[sp - 1].AsBool)
                    {
                        _pc = instruction.A;
                    }

                    break;
                case OpCode.JumpIfTrue:
                    if (stack[sp - 1].AsBool)
                    {
                        _pc = instruction.A;
                    }

                    break;

                case OpCode.Pop:
                    sp--;
                    break;

                case OpCode.MemberF:
                {
                    var target = stack[sp - 1];
                    var part = (instruction.A, target.O) switch
                    {
                        (0, VectorValue v) => v.X,
                        (1, VectorValue v) => v.Y,
                        (2, VectorValue v) => v.Z,
                        (0, ColorValue c) => c.R,
                        (1, ColorValue c) => c.G,
                        (2, ColorValue c) => c.B,
                        (3, ColorValue c) => c.A,
                        (0, QuaternionValue q) => q.X,
                        (1, QuaternionValue q) => q.Y,
                        (2, QuaternionValue q) => q.Z,
                        (3, QuaternionValue q) => q.W,
                        _ => (double?)null,
                    };
                    if (part is null)
                    {
                        _sp = sp;
                        throw new VmFault(Failed(at, $"{target.Kind} has no component {instruction.A}."));
                    }

                    stack[sp - 1] = Slot.Float(part.Value);
                    break;
                }

                case OpCode.MemberS:
                {
                    var target = stack[sp - 1];
                    string? text = (instruction.A, target.Kind) switch
                    {
                        (0, SlotKind.Ref) when frame.Host is not null && !target.IsNoneRef => frame.Host.NameOf(target.AsRef),
                        (1, SlotKind.Error) => ((HearthError)target.O!).Code.ToString(),
                        (2, SlotKind.Error) => ((HearthError)target.O!).Message,
                        _ => null,
                    };
                    if (text is null)
                    {
                        _sp = sp;
                        throw new VmFault(Failed(at, instruction.A == 0 ? "A resident's name is read from a resident who is here." : "Only an error has a code and a message."));
                    }

                    stack[sp - 1] = Slot.Of(text);
                    break;
                }

                case OpCode.Emit:
                    _sp = sp;
                    if (frame.Host is null)
                    {
                        throw new VmFault(Failed(at, "This Ember has no host to emit its event through."));
                    }

                    frame.Host.Emit(instruction.A, stack.AsSpan(sp - instruction.B, instruction.B));
                    sp -= instruction.B;
                    break;

                case OpCode.CallBuiltin:
                {
                    var failure = RunBuiltIn((BuiltIn)instruction.A, instruction.B, stack, ref sp, frame, at);
                    if (failure is not null)
                    {
                        _sp = sp;
                        throw new VmFault(failure);
                    }

                    break;
                }

                case OpCode.Call:
                {
                    _sp = sp;
                    var callee = frame.Functions[instruction.A];
                    var argc = instruction.B;
                    if (argc > callee.Locals)
                    {
                        throw new VmFault(Failed(at, $"{callee.Name} was called with {argc} argument(s) for {callee.Locals} parameter(s)."));
                    }

                    var calleeBase = sp - argc;
                    var needed = calleeBase + callee.Locals + callee.MaxStack + 4;
                    if (needed > _stack.Length)
                    {
                        Grow(needed, sp);
                        stack = _stack;
                    }

                    if (_calls.Count >= MaxDepth)
                    {
                        throw new VmFault(Failed(at, $"Calls nest {MaxDepth} deep here, which is as far as an Ember's functions go."));
                    }

                    // The arguments are the callee's first locals. The rest are cleared to none.
                    _calls[^1] = _calls[^1] with { Pc = _pc };
                    Array.Clear(stack, sp, callee.Locals - argc);
                    _localsBase = calleeBase;
                    _sp = sp = calleeBase + callee.Locals;
                    _calls.Add(new Call(callee, 0, calleeBase));
                    Enter(callee, 0);
                    code = _code;
                    spans = _spans;
                    break;
                }

                case OpCode.Return:
                {
                    _sp = sp;
                    var result = instruction.A == 0 ? Slot.None : stack[sp - 1];
                    if (_calls.Count == 1)
                    {
                        return Result<Slot>.Ok(result);
                    }

                    // A returning function leaves nothing behind: not its locals, not a recover it opened.
                    var calleeBase = _localsBase;
                    _calls.RemoveAt(_calls.Count - 1);
                    while (_recoveries.Count > 0 && _recoveries[^1].Depth > _calls.Count)
                    {
                        _recoveries.RemoveAt(_recoveries.Count - 1);
                    }

                    var caller = _calls[^1];
                    _localsBase = caller.LocalsBase;
                    _sp = sp = calleeBase;
                    Enter(caller.Chunk, caller.Pc);
                    code = _code;
                    spans = _spans;
                    if (instruction.A == 1)
                    {
                        stack[sp++] = result;
                    }

                    break;
                }

                case OpCode.TryPush:
                    _sp = sp;
                    _recoveries.Add(new Recovery(_chunk, instruction.A, sp, _calls.Count));
                    break;

                case OpCode.TryPop:
                    _recoveries.RemoveAt(_recoveries.Count - 1);
                    break;

                case OpCode.LocalGet:
                    stack[sp++] = stack[_localsBase + instruction.A];
                    break;

                case OpCode.LocalSet:
                    stack[_localsBase + instruction.A] = stack[--sp];
                    break;

                default:
                    _sp = sp;
                    throw new VmFault(new HearthError(ErrorCode.ExecutionError, $"The VM met {instruction.Code}, which it does not run.", Where(at), at));
            }
        }
    }

    private static HearthError Failed(SourceSpan at, string message) => new(ErrorCode.ExecutionError, message, Where(at), at);

    /// <summary>The fault for a slot that should hold a collection and holds nothing yet.</summary>
    private static HearthError? NoCollection(Slot slot, SourceSpan at) => slot.O is Value ? null : Failed(at, "This collection has no value yet.");

    private static IReadOnlyList<Value> Items(Slot slot) => slot.O switch
    {
        ListValue list => list.Items,
        ArrayValue array => array.Items,
        SetValue set => set.Items,
        _ => [],
    };

    private static IReadOnlyList<KeyValuePair<string, Value>>? Entries(Slot slot) => slot.O switch
    {
        MapValue map => map.Entries,
        BagValue bag => bag.Entries,
        _ => null,
    };

    /// <summary>True when an index is inside a collection; otherwise the typed error for it. At the end is a valid place to insert.</summary>
    private static bool InRange(int index, int count, SourceSpan at, out HearthError? fault, bool atEnd = false)
    {
        fault = null;
        if (index < 0 || index > count - (atEnd ? 0 : 1))
        {
            fault = Failed(at, $"Index {index} is outside a collection of {count}.");
        }

        return fault is null;
    }

    private static string Where(SourceSpan at) => $"line:{at.Line} column:{at.Column}";

    private static double Number(Slot slot) => slot.Kind == SlotKind.Int ? slot.I : slot.F;

    /// <summary>Replaces a numeric argument with an integer. An infinite or out-of-range number is an error.</summary>
    private static HearthError? Round(Slot[] stack, int sp, double rounded, SourceSpan at)
    {
        if (!double.IsFinite(rounded) || rounded is < long.MinValue or > long.MaxValue)
        {
            return Failed(at, $"{rounded} cannot be an integer.");
        }

        stack[sp - 1] = Slot.Of((long)rounded);
        return null;
    }

    /// <summary>Runs a built-in over arguments on the stack. Returns its error, or null when it ran.</summary>
    private static HearthError? RunBuiltIn(BuiltIn builtIn, int arguments, Slot[] stack, ref int sp, Frame frame, SourceSpan at)
    {
        switch (builtIn)
        {
            case BuiltIn.MakeList:
            case BuiltIn.MakeArray:
            case BuiltIn.MakeMap:
            {
                var count = builtIn == BuiltIn.MakeMap ? arguments * 2 : arguments;
                var values = new Value[count];
                for (var i = 0; i < count; i++)
                {
                    values[i] = stack[sp - count + i].ToValue()!;
                }

                var keys = new string[arguments];
                if (builtIn == BuiltIn.MakeMap)
                {
                    for (var i = 0; i < arguments; i++)
                    {
                        keys[i] = stack[sp - count + 2 * i].AsString!;
                    }
                }

                sp -= count;
                stack[sp++] = Slot.Of(builtIn switch
                {
                    BuiltIn.MakeList => new ListValue(values),
                    BuiltIn.MakeArray => new ArrayValue(values),
                    _ => new MapValue(keys.Select((key, i) => new KeyValuePair<string, Value>(key, values[2 * i + 1]))),
                });
                break;
            }

            case BuiltIn.Count:
            {
                if (NoCollection(stack[sp - 1], at) is { } none)
                {
                    return none;
                }

                var counted = (Value)stack[sp - 1].O!;
                stack[sp - 1] = Slot.Of(ValueChecks.Count(counted) ?? 0);
                break;
            }

            case BuiltIn.Contains:
            {
                var needle = stack[--sp].ToValue()!;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                stack[sp - 1] = Slot.Of(Entries(collection) is { } keyed ? needle is StringValue text && keyed.Any(pair => pair.Key == text.Item) : Items(collection).Any(item => item.Equals(needle)));
                break;
            }

            case BuiltIn.Pick:
            {
                var index = (int)stack[--sp].I;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                // A dictionary or a bag yields its keys, in key order.
                var count = Entries(collection)?.Count ?? Items(collection).Count;
                if (!InRange(index, count, at, out var outside))
                {
                    return outside;
                }

                stack[sp - 1] = Entries(collection) is { } keyed ? Slot.Of(keyed[index].Key) : Slot.Of(Items(collection)[index]);
                break;
            }

            case BuiltIn.GetKey:
            {
                var key = stack[--sp].AsString!;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                var found = Entries(collection)?.FirstOrDefault(pair => pair.Key == key);
                if (found is not { Value: { } value })
                {
                    return Failed(at, $"No key \"{key}\" in this dictionary or bag.");
                }

                stack[sp - 1] = Slot.Of(value);
                break;
            }

            case BuiltIn.SetKey:
            {
                var value = stack[--sp];
                var key = stack[--sp].AsString!;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                if (Entries(collection) is not { } keyed)
                {
                    return Failed(at, "setKey writes a dictionary or a bag.");
                }

                var replaced = keyed.Where(pair => pair.Key != key).Append(new KeyValuePair<string, Value>(key, value.ToValue()!));
                stack[sp - 1] = Slot.Of(collection.Kind == SlotKind.Bag ? new BagValue(replaced) : new MapValue(replaced));
                break;
            }

            case BuiltIn.RemoveKey:
            {
                var key = stack[--sp].AsString!;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                if (Entries(collection) is not { } keyed)
                {
                    return Failed(at, "removeKey reads a dictionary or a bag.");
                }

                var kept = keyed.Where(pair => pair.Key != key);
                stack[sp - 1] = Slot.Of(collection.Kind == SlotKind.Bag ? new BagValue(kept) : new MapValue(kept));
                break;
            }

            case BuiltIn.IndexOf:
            case BuiltIn.Remove:
            {
                var needle = stack[--sp].ToValue()!;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                var items = Items(collection);
                var found = -1;
                for (var i = 0; i < items.Count && found < 0; i++)
                {
                    if (items[i].Equals(needle))
                    {
                        found = i;
                    }
                }

                if (builtIn == BuiltIn.IndexOf)
                {
                    stack[sp - 1] = Slot.Of((long)found);
                    break;
                }

                var remaining = (found < 0 ? items : items.Where((_, position) => position != found)).ToArray();
                stack[sp - 1] = Slot.Of(collection.Kind switch
                {
                    SlotKind.Array => new ArrayValue(remaining),
                    SlotKind.Set => new SetValue(remaining),
                    _ => new ListValue(remaining),
                });
                break;
            }

            case BuiltIn.Add:
            {
                var item = stack[--sp].ToValue()!;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                // A bag mints an id for the item, so two equal items stay distinct.
                stack[sp - 1] = collection.Kind switch
                {
                    SlotKind.List => Slot.Of(new ListValue([.. Items(collection), item])),
                    SlotKind.Array => Slot.Of(new ArrayValue([.. Items(collection), item])),
                    SlotKind.Set => Slot.Of(new SetValue([.. Items(collection), item])),
                    SlotKind.Bag when frame.Host is { } host => Slot.Of(new BagValue([.. Entries(collection)!, new KeyValuePair<string, Value>(host.MintId(), item)])),
                    _ => Slot.None,
                };
                break;
            }

            case BuiltIn.InsertAt:
            {
                var item = stack[--sp].ToValue()!;
                var index = (int)stack[--sp].I;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                var items = Items(collection);
                if (!InRange(index, items.Count, at, out var outside, atEnd: true))
                {
                    return outside;
                }

                var inserted = new List<Value>(items.Count + 1);
                inserted.AddRange(items.Take(index));
                inserted.Add(item);
                inserted.AddRange(items.Skip(index));
                stack[sp - 1] = Slot.Of(collection.Kind == SlotKind.Array ? new ArrayValue(inserted) : new ListValue(inserted));
                break;
            }

            case BuiltIn.SetAt:
            case BuiltIn.RemoveAt:
            {
                var index = (int)stack[--sp].I;
                var item = builtIn == BuiltIn.SetAt ? stack[--sp].ToValue()! : null;
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                var items = Items(collection);
                if (!InRange(index, items.Count, at, out var outside))
                {
                    return outside;
                }

                var changed = items.ToArray();
                if (item is null)
                {
                    changed = items.Where((_, position) => position != index).ToArray();
                }
                else
                {
                    changed[index] = item;
                }

                stack[sp - 1] = Slot.Of(collection.Kind == SlotKind.Array ? new ArrayValue(changed) : new ListValue(changed));
                break;
            }

            case BuiltIn.Clear:
            {
                var collection = stack[sp - 1];
                if (NoCollection(collection, at) is { } none)
                {
                    return none;
                }

                stack[sp - 1] = Slot.Of(collection.Kind switch
                {
                    SlotKind.Array => ArrayValue.Empty,
                    SlotKind.Map => MapValue.Empty,
                    SlotKind.Bag => BagValue.Empty,
                    SlotKind.Set => SetValue.Empty,
                    _ => ListValue.Empty,
                });
                break;
            }


            case BuiltIn.Abs:
                if (stack[sp - 1].Kind == SlotKind.Int)
                {
                    if (stack[sp - 1].I == long.MinValue)
                    {
                        return Failed(at, "The smallest integer has no positive form.");
                    }

                    stack[sp - 1] = Slot.Of(Math.Abs(stack[sp - 1].I));
                }
                else
                {
                    stack[sp - 1] = Slot.Number(stack[sp - 1].Kind, Math.Abs(stack[sp - 1].F));
                }

                break;
            case BuiltIn.Floor:
                return Round(stack, sp, Math.Floor(Number(stack[sp - 1])), at);
            case BuiltIn.Ceil:
                return Round(stack, sp, Math.Ceiling(Number(stack[sp - 1])), at);
            case BuiltIn.Round:
                return Round(stack, sp, Math.Round(Number(stack[sp - 1]), MidpointRounding.AwayFromZero), at);
            case BuiltIn.Sqrt:
            {
                var under = Number(stack[sp - 1]);
                if (under < 0)
                {
                    return Failed(at, "The square root of a negative number is not a real number.");
                }

                stack[sp - 1] = Slot.Float(Math.Sqrt(under));
                break;
            }

            case BuiltIn.Min:
            case BuiltIn.Max:
            {
                var b = stack[--sp];
                var a = stack[sp - 1];
                var lowest = builtIn == BuiltIn.Min;
                if (a.Kind == SlotKind.Int && b.Kind == SlotKind.Int)
                {
                    stack[sp - 1] = Slot.Of(lowest ? Math.Min(a.I, b.I) : Math.Max(a.I, b.I));
                }
                else
                {
                    // Same type, or an Int beside it: the result keeps the type that is not the Int.
                    var kind = a.Kind == SlotKind.Int ? b.Kind : a.Kind;
                    var x = Number(a);
                    var y = Number(b);
                    stack[sp - 1] = Slot.Number(kind, lowest ? Math.Min(x, y) : Math.Max(x, y));
                }

                break;
            }

            case BuiltIn.Clamp:
            {
                var high = stack[--sp];
                var low = stack[--sp];
                var value = stack[sp - 1];
                if (value.Kind == SlotKind.Int && low.Kind == SlotKind.Int && high.Kind == SlotKind.Int)
                {
                    stack[sp - 1] = Slot.Of(Math.Clamp(value.I, low.I, high.I));
                }
                else
                {
                    var x = Number(value);
                    var lowNumber = Number(low);
                    var highNumber = Number(high);
                    stack[sp - 1] = Slot.Number(value.Kind == SlotKind.Int ? SlotKind.Float : value.Kind, x < lowNumber ? lowNumber : x > highNumber ? highNumber : x);
                }

                break;
            }

            case BuiltIn.Lerp:
            {
                var t = stack[--sp];
                var end = stack[--sp];
                stack[sp - 1] = Slot.Float(stack[sp - 1].F + (end.F - stack[sp - 1].F) * t.F);
                break;
            }

            case BuiltIn.Now:
                stack[sp++] = Slot.Number(SlotKind.Time, frame.Now);
                break;
            case BuiltIn.Vec:
            {
                var z = stack[--sp];
                var y = stack[--sp];
                var x = stack[--sp];
                stack[sp++] = Slot.Of(new VectorValue(x.F, y.F, z.F));
                break;
            }

            case BuiltIn.Color:
            {
                var a = stack[--sp];
                var b = stack[--sp];
                var g = stack[--sp];
                var r = stack[--sp];
                stack[sp++] = Slot.Of(new ColorValue(r.F, g.F, b.F, a.F));
                break;
            }

            case BuiltIn.Log:
                if (frame.Host is null)
                {
                    return Failed(at, "This Ember has no host to log through.");
                }

                frame.Host.Log(stack[sp - 1].Kind == SlotKind.String ? stack[sp - 1].AsString! : stack[sp - 1].ToString());
                stack[sp - 1] = Slot.None;
                break;

            case BuiltIn.Advance:
                // Virtual time moves by a test's when step, not from inside a body.
                return Failed(at, "advance moves a test's virtual time. It is a when step, not a built-in of a body.");

            case BuiltIn.Concat:
            {
                var right = stack[--sp];
                stack[sp - 1] = Slot.Of(string.Concat(stack[sp - 1].AsString, right.AsString));
                break;
            }

            default:
                return Failed(at, $"The VM does not run {builtIn}.");
        }

        return null;
    }
}
