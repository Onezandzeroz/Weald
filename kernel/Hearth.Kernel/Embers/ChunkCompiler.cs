using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using BinaryOp = Hearth.Kindling.Grammar.BinaryOp;
using UnaryOp = Hearth.Kindling.Grammar.UnaryOp;

namespace Hearth.Kernel.Embers;

/// <summary>
/// Turns a typed tree or a typed body into a chunk for the VM. The tree is already typed, so every
/// instruction knows its operands. One compiler serves one chunk; the loops and recover blocks it is
/// inside are kept as it goes, so a break or a continue closes the recover blocks it leaves.
/// </summary>
internal sealed class ChunkCompiler
{
    private sealed record Loop(int Top, int Recoveries, List<int> Breaks);

    private readonly ChunkBuilder _b;

    private Loop? _loop;

    private int _recoveries;

    private ChunkCompiler(int locals, SourceSpan end)
    {
        _b = new ChunkBuilder { Locals = locals };
        End = end;
    }

    /// <summary>The position an empty body's return is reported at.</summary>
    private SourceSpan End { get; }

    /// <summary>Compiles an expression to a chunk that leaves its value on the stack. The chunk's locals are its caller's arguments.</summary>
    public static Chunk Compile(TExpr tree, string name, int locals = 0)
    {
        var compiler = new ChunkCompiler(locals, tree.At);
        compiler.Expression(tree);
        compiler._b.Emit(OpCode.Return, 1, 0, tree.At);
        return compiler._b.Finish(name);
    }

    /// <summary>Compiles the body of a function or a handler. Its parameters are the chunk's first locals, in order.</summary>
    public static Chunk Compile(IReadOnlyList<TStmt> body, string name, int locals, SourceSpan end)
    {
        var compiler = new ChunkCompiler(locals, end);
        compiler.Statements(body);
        compiler._b.Emit(OpCode.Return, 0, 0, body.Count > 0 ? body[^1].At : end);
        return compiler._b.Finish(name);
    }

    private void Statements(IReadOnlyList<TStmt> body)
    {
        foreach (var statement in body)
        {
            Statement(statement);
        }
    }

    /// <summary>Leaves the recover blocks the compiler is inside above <paramref name="below"/>. A jump out of a try closes its recover first.</summary>
    private void CloseRecoveries(int below)
    {
        while (_recoveries > below)
        {
            _b.Emit(OpCode.TryPop, 0, 0, End);
            _recoveries--;
        }
    }

    private void Statement(TStmt statement)
    {
        var b = _b;
        switch (statement)
        {
            case TWrite write:
                Expression(write.Value);
                if (write.Target.Variable is { } variable)
                {
                    b.Op(OpCode.StoreVar, variable.Index, 0, write.At, pops: 1, pushes: 0);
                }
                else
                {
                    b.Op(OpCode.LocalSet, write.Target.Local ?? 0, 0, write.At, pops: 1, pushes: 0);
                }

                break;

            case TCallStatement call:
                Expression(call.Call);
                b.Op(OpCode.Pop, 0, 0, call.At, pops: 1, pushes: 0);
                break;

            case TEmit emit:
                foreach (var argument in emit.Arguments)
                {
                    Expression(argument);
                }

                b.Op(OpCode.Emit, emit.Port, emit.Arguments.Count, emit.At, pops: emit.Arguments.Count, pushes: 0);
                break;

            case TIf iff:
            {
                Expression(iff.Condition);
                var atCondition = b.Depth;
                var otherwise = b.Jump(OpCode.JumpIfFalse, iff.At);
                b.Op(OpCode.Pop, 0, 0, iff.At, pops: 1, pushes: 0);
                Statements(iff.Then);
                b.Depth = atCondition;
                if (iff.Else.Count == 0)
                {
                    b.Patch(otherwise);
                    b.Op(OpCode.Pop, 0, 0, iff.At, pops: 1, pushes: 0);
                }
                else
                {
                    var end = b.Jump(OpCode.Jump, iff.At);
                    b.Patch(otherwise);
                    b.Op(OpCode.Pop, 0, 0, iff.At, pops: 1, pushes: 0);
                    Statements(iff.Else);
                    b.Patch(end);
                    b.Depth = atCondition;
                }

                break;
            }

            case TWhile whileLoop:
            {
                var top = b.Position;
                var atTop = b.Depth;
                var outer = _loop;
                var loop = new Loop(top, _recoveries, []);
                _loop = loop;
                Expression(whileLoop.Condition);
                var exit = b.Jump(OpCode.JumpIfFalse, whileLoop.At);
                b.Op(OpCode.Pop, 0, 0, whileLoop.At, pops: 1, pushes: 0);
                Statements(whileLoop.Body);
                b.Depth = atTop;
                b.Emit(OpCode.Jump, top, 0, whileLoop.At);
                foreach (var jump in loop.Breaks)
                {
                    b.Patch(jump);
                }

                b.Patch(exit);
                b.Depth = atTop;
                b.Op(OpCode.Pop, 0, 0, whileLoop.At, pops: 1, pushes: 0);
                _loop = outer;
                break;
            }

            case TTry guard:
            {
                var push = b.Position;
                b.Emit(OpCode.TryPush, -1, 0, guard.At);
                _recoveries++;
                Statements(guard.Body);
                b.Emit(OpCode.TryPop, 0, 0, guard.At);
                _recoveries--;
                var end = b.Jump(OpCode.Jump, guard.At);
                b.Patch(push);
                b.Op(OpCode.LocalSet, guard.ErrorLocal, 0, guard.At, pops: 1, pushes: 0);
                Statements(guard.Recover);
                b.Patch(end);
                break;
            }

            case TReturn ret:
                if (ret.Value is not null)
                {
                    Expression(ret.Value);
                }

                b.Emit(OpCode.Return, ret.Value is null ? 0 : 1, 0, ret.At);
                b.Depth = 0;
                break;

            case TBlock block:
                Statements(block.Body);
                break;

            case TBreak:
                if (_loop is not { } broken)
                {
                    throw new InvalidOperationException("A break was checked outside a loop.");
                }

                CloseRecoveries(broken.Recoveries);
                broken.Breaks.Add(b.Jump(OpCode.Jump, statement.At));
                break;

            case TContinue:
                if (_loop is not { } continued)
                {
                    throw new InvalidOperationException("A continue was checked outside a loop.");
                }

                CloseRecoveries(continued.Recoveries);
                b.Emit(OpCode.Jump, continued.Top, 0, statement.At);
                break;

            default:
                throw new InvalidOperationException($"A {statement.GetType().Name} does not compile into a chunk.");
        }
    }

    private void Expression(TExpr tree)
    {
        var b = _b;
        switch (tree)
        {
            case TConst constant:
                switch (constant.Type.Kind)
                {
                    case FieldKind.Float:
                        b.Push(OpCode.LoadF, b.Float(((FloatValue)constant.Value).Item), 0, constant.At);
                        break;
                    case FieldKind.Angle:
                        b.Push(OpCode.LoadF, b.Float(((AngleValue)constant.Value).Radians), 0, constant.At);
                        break;
                    case FieldKind.Duration:
                        b.Push(OpCode.LoadF, b.Float(((DurationValue)constant.Value).Seconds), 0, constant.At);
                        break;
                    case FieldKind.Time:
                        b.Push(OpCode.LoadF, b.Float(((TimeValue)constant.Value).Seconds), 0, constant.At);
                        break;
                    case FieldKind.Int:
                        b.Push(OpCode.LoadI, b.Int(((IntValue)constant.Value).Item), 0, constant.At);
                        break;
                    case FieldKind.Bool:
                        b.Push(OpCode.LoadB, ((BoolValue)constant.Value).Item ? 1 : 0, 0, constant.At);
                        break;
                    case FieldKind.String:
                        b.Push(OpCode.LoadS, b.String(((StringValue)constant.Value).Item), 0, constant.At);
                        break;
                    case FieldKind.Ref:
                        // `none` is an empty reference, not no value: a comparison or a write sees a reference that is none.
                        b.Push(OpCode.LoadV, b.Value(constant.Value), 0, constant.At);
                        break;
                    default:
                        b.Push(OpCode.LoadV, b.Value(constant.Value), 0, constant.At);
                        break;
                }

                break;

            case TLoad load:
                b.Push(OpCode.LoadVar, load.Variable.Index, 0, load.At);
                break;
            case TUse use:
                b.Push(OpCode.LoadUse, use.Use.Index, 0, use.At);
                break;
            case TListLit list:
                foreach (var item in list.Items)
                {
                    Expression(item);
                }

                b.Op(OpCode.CallBuiltin, (int)(list.Type.Kind == FieldKind.Array ? BuiltIn.MakeArray : BuiltIn.MakeList), list.Items.Count, list.At, pops: list.Items.Count);
                break;
            case TMapLit map:
                foreach (var (key, value) in map.Entries)
                {
                    b.Push(OpCode.LoadS, b.String(key), 0, map.At);
                    Expression(value);
                }

                b.Op(OpCode.CallBuiltin, (int)BuiltIn.MakeMap, map.Entries.Count, map.At, pops: map.Entries.Count * 2);
                break;
            case TDelay delay:
                b.Push(OpCode.LoadNode, delay.Spec.Index, 0, delay.At);
                break;
            case TLocal local:
                b.Push(OpCode.LocalGet, local.Local.Index, 0, local.At);
                break;
            case TCallFunction call:
                foreach (var argument in call.Arguments)
                {
                    Expression(argument);
                }

                b.Op(OpCode.Call, call.Function, call.Arguments.Count, call.At, pops: call.Arguments.Count);
                break;
            case TMember member:
                Expression(member.Target);
                if (member.Target.Type.IsResidentRef || member.Target.Type == TypeCatalog.Error)
                {
                    b.Op(OpCode.MemberS, member.Target.Type.IsResidentRef ? 0 : member.Name == "code" ? 1 : 2, 0, member.At, pops: 1);
                }
                else
                {
                    b.Op(OpCode.MemberF, Component(member.Target.Type, member.Name), 0, member.At, pops: 1);
                }

                break;
            case TCall call:
                foreach (var argument in call.Arguments)
                {
                    Expression(argument);
                }

                b.Op(OpCode.CallBuiltin, (int)call.BuiltIn, call.Arguments.Count, call.At, pops: call.Arguments.Count);
                break;
            case TUnary { Op: UnaryOp.Negate } negate:
                Expression(negate.Operand);
                b.Op(negate.Type.Kind == FieldKind.Int ? OpCode.NegI : OpCode.NegF, 0, 0, negate.At, pops: 1);
                break;
            case TUnary not:
                Expression(not.Operand);
                b.Op(OpCode.Not, 0, 0, not.At, pops: 1);
                break;
            case TBinary binary:
                Binary(binary);
                break;
            case TConditional conditional:
            {
                Expression(conditional.Condition);
                var atCondition = b.Depth;
                var otherwise = b.Jump(OpCode.JumpIfFalse, conditional.At);
                b.Op(OpCode.Pop, 0, 0, conditional.At, pops: 1, pushes: 0);
                Expression(conditional.Then);
                var atResult = b.Depth;
                var end = b.Jump(OpCode.Jump, conditional.At);
                b.Patch(otherwise);
                b.Depth = atCondition;
                b.Op(OpCode.Pop, 0, 0, conditional.At, pops: 1, pushes: 0);
                Expression(conditional.Else);
                b.Patch(end);
                b.Depth = atResult;
                break;
            }

            case TConvert convert:
                Expression(convert.Operand);
                b.Op(OpCode.IntToFloat, 0, 0, convert.At, pops: 1);
                break;
            default:
                throw new InvalidOperationException($"A {tree.GetType().Name} does not compile into a chunk.");
        }
    }

    private void Binary(TBinary binary)
    {
        var b = _b;
        switch (binary.Op)
        {
            case BinaryOp.And or BinaryOp.Or:
                // Short-circuit: the first operand's answer is kept when it settles the result.
                Expression(binary.Left);
                var end = b.Jump(binary.Op == BinaryOp.And ? OpCode.JumpIfFalse : OpCode.JumpIfTrue, binary.At);
                b.Op(OpCode.Pop, 0, 0, binary.At, pops: 1, pushes: 0);
                Expression(binary.Right);
                b.Patch(end);
                return;

            case BinaryOp.Equal or BinaryOp.NotEqual or BinaryOp.Less or BinaryOp.Greater or BinaryOp.LessEqual or BinaryOp.GreaterEqual:
                Expression(binary.Left);
                Expression(binary.Right);
                b.Op(Comparison(binary.Op, binary.Left.Type), 0, 0, binary.At, pops: 2);
                if (binary.Op == BinaryOp.NotEqual)
                {
                    b.Op(OpCode.Not, 0, 0, binary.At, pops: 1);
                }

                return;
        }

        if (binary.Type == FieldType.String)
        {
            // Two strings join with +.
            Expression(binary.Left);
            Expression(binary.Right);
            b.Op(OpCode.CallBuiltin, (int)BuiltIn.Concat, 2, binary.At, pops: 2);
            return;
        }

        Expression(binary.Left);
        Expression(binary.Right);
        if (binary.Left.Type.Kind == FieldKind.Int)
        {
            b.Op(binary.Op switch
            {
                BinaryOp.Add => OpCode.AddI,
                BinaryOp.Subtract => OpCode.SubI,
                BinaryOp.Multiply => OpCode.MulI,
                BinaryOp.Divide => OpCode.DivI,
                _ => OpCode.ModI,
            }, 0, 0, binary.At, pops: 2);
            return;
        }

        // A float, an angle, a duration or a time: the result keeps the unit of the declared type.
        b.Op(binary.Op switch
        {
            BinaryOp.Add => OpCode.AddF,
            BinaryOp.Subtract => OpCode.SubF,
            BinaryOp.Multiply => OpCode.MulF,
            BinaryOp.Divide => OpCode.DivF,
            _ => OpCode.ModF,
        }, (int)Slot.KindOf(binary.Type.Kind), 0, binary.At, pops: 2);
    }

    private static OpCode Comparison(BinaryOp op, FieldType operand) => (op, operand.Kind) switch
    {
        (BinaryOp.Equal, FieldKind.Int) => OpCode.EqI,
        (BinaryOp.Equal, _) => Equality(operand),
        (BinaryOp.Less, FieldKind.Int) => OpCode.LtI,
        (BinaryOp.Less, _) => OpCode.LtF,
        (BinaryOp.LessEqual, FieldKind.Int) => OpCode.LeI,
        (BinaryOp.LessEqual, _) => OpCode.LeF,
        (BinaryOp.Greater, FieldKind.Int) => OpCode.GtI,
        (BinaryOp.Greater, _) => OpCode.GtF,
        (BinaryOp.GreaterEqual, FieldKind.Int) => OpCode.GeI,
        _ => OpCode.GeF,
    };

    private static OpCode Equality(FieldType operand) => operand.Kind switch
    {
        FieldKind.Bool => OpCode.EqB,
        FieldKind.String => OpCode.EqS,
        FieldKind.Ref => OpCode.EqRef,
        FieldKind.Float or FieldKind.Angle or FieldKind.Duration or FieldKind.Time => OpCode.EqF,
        _ => OpCode.EqV,
    };

    private static int Component(FieldType target, string name) => target.Kind switch
    {
        FieldKind.Color => name switch { "r" => 0, "g" => 1, "b" => 2, _ => 3 },
        FieldKind.Quaternion => name switch { "x" => 0, "y" => 1, "z" => 2, _ => 3 },
        _ => name switch { "x" => 0, "y" => 1, _ => 2 },
    };
}
