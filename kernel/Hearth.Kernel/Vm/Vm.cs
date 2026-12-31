using Hearth.Kernel.Errors;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Vm;

/// <summary>
/// The typed stack machine. It runs one chunk against a frame and returns a result: a slot, or a typed
/// error carrying the source position of the instruction that failed. Fuel is spent from the caller's budget,
/// which one Ember shares across its chunks in a tick. It holds no state between runs
/// except its stack, so a program that does not build compound values allocates nothing.
/// </summary>
public sealed class Vm
{
    private Slot[] _stack = new Slot[64];

    public Result<Slot> Run(Chunk chunk, Frame frame, ref Fuel fuel)
    {
        var code = chunk.Code;
        var spans = chunk.Spans;
        if (_stack.Length < chunk.MaxStack)
        {
            _stack = new Slot[chunk.MaxStack];
        }

        var stack = _stack;
        int sp = 0, pc = 0;
        try
        {
            while (true)
            {
                var instruction = code[pc];
                pc++;
                fuel.Spend(1, chunk.Name);
                switch (instruction.Code)
                {
                    case OpCode.LoadF:
                        stack[sp++] = Slot.Float(chunk.Floats[instruction.A]);
                        break;
                    case OpCode.LoadI:
                        stack[sp++] = Slot.Of(chunk.Ints[instruction.A]);
                        break;
                    case OpCode.LoadS:
                        stack[sp++] = Slot.Of(chunk.Strings[instruction.A]);
                        break;
                    case OpCode.LoadB:
                        stack[sp++] = Slot.Of(instruction.A != 0);
                        break;
                    case OpCode.LoadNone:
                        stack[sp++] = Slot.None;
                        break;
                    case OpCode.LoadV:
                        stack[sp++] = Slot.Of(chunk.Values[instruction.A]);
                        break;
                    case OpCode.LoadVar:
                        stack[sp++] = frame.Variables[instruction.A];
                        break;
                    case OpCode.LoadNode:
                        stack[sp++] = frame.Nodes[instruction.A];
                        break;
                    case OpCode.StoreVar:
                        frame.Variables[instruction.A] = stack[sp - 1];
                        break;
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
                            return Fail(spans[pc - 1], "Division by zero.");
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
                            return Fail(spans[pc - 1], "Remainder by zero.");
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
                            return Fail(spans[pc - 1], "Division by zero.");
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
                            return Fail(spans[pc - 1], "Remainder by zero.");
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
                        pc = instruction.A;
                        break;
                    case OpCode.JumpIfFalse:
                        if (!stack[sp - 1].AsBool)
                        {
                            pc = instruction.A;
                        }

                        break;
                    case OpCode.JumpIfTrue:
                        if (stack[sp - 1].AsBool)
                        {
                            pc = instruction.A;
                        }

                        break;

                    case OpCode.Pop:
                        sp--;
                        break;

                    case OpCode.MemberF:
                    {
                        var target = stack[--sp];
                        var parts = target.O switch
                        {
                            VectorValue v => new[] { v.X, v.Y, v.Z },
                            ColorValue c => new[] { c.R, c.G, c.B, c.A },
                            QuaternionValue q => new[] { q.X, q.Y, q.Z, q.W },
                            _ => [],
                        };
                        if (instruction.A >= parts.Length)
                        {
                            return Fail(spans[pc - 1], $"{target.Kind} has no component {instruction.A}.");
                        }

                        stack[sp++] = Slot.Float(parts[instruction.A]);
                        break;
                    }

                    case OpCode.CallBuiltin:
                        if (Call((BuiltIn)instruction.A, stack, ref sp, frame, spans[pc - 1]) is { } failure)
                        {
                            return failure;
                        }

                        break;

                    case OpCode.Return:
                        return Result<Slot>.Ok(instruction.A == 0 ? Slot.None : stack[sp - 1]);
                    default:
                        return Result<Slot>.Fail(new HearthError(ErrorCode.ExecutionError, $"The VM met {instruction.Code}, which it does not run.", Where(spans[pc - 1]), spans[pc - 1]));
                }
            }
        }
        catch (HearthException exception)
        {
            return Result<Slot>.Fail(exception.Error.WithDetail("at", Where(spans[Math.Min(pc - 1, spans.Length - 1)])));
        }
        catch (IndexOutOfRangeException)
        {
            // A stack or frame index out of range is a compiler bug. It is still a typed error, at the instruction.
            return Result<Slot>.Fail(new HearthError(ErrorCode.ExecutionError, "The VM read outside its frame.", Where(spans[Math.Min(pc - 1, spans.Length - 1)]), spans[Math.Min(pc - 1, spans.Length - 1)]));
        }
    }

    private static HearthError Fail(SourceSpan at, string message) => new(ErrorCode.ExecutionError, message, Where(at), at);

    private static string Where(SourceSpan at) => $"line:{at.Line} column:{at.Column}";

    private static double Number(Slot slot) => slot.Kind == SlotKind.Int ? slot.I : slot.F;

    /// <summary>Replaces a numeric argument with an integer. An infinite or out-of-range number is an error.</summary>
    private static HearthError? Round(Slot[] stack, int sp, double rounded, SourceSpan at)
    {
        if (!double.IsFinite(rounded) || rounded is < long.MinValue or > long.MaxValue)
        {
            return Fail(at, $"{rounded} cannot be an integer.");
        }

        stack[sp - 1] = Slot.Of((long)rounded);
        return null;
    }

    /// <summary>Runs a built-in over arguments on the stack. Returns its error, or null when it ran.</summary>
    private static HearthError? Call(BuiltIn builtIn, Slot[] stack, ref int sp, Frame frame, SourceSpan at)
    {
        switch (builtIn)
        {
            case BuiltIn.Abs:
                if (stack[sp - 1].Kind == SlotKind.Int)
                {
                    if (stack[sp - 1].I == long.MinValue)
                    {
                        return Fail(at, "The smallest integer has no positive form.");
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
                    return Fail(at, "The square root of a negative number is not a real number.");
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
            case BuiltIn.Advance:
                // Both act on the host rather than on values. Each takes one argument and gives none.
                stack[sp - 1] = Slot.None;
                break;
            default:
                return Fail(at, $"The VM does not run {builtIn}.");
        }

        return null;
    }
}
