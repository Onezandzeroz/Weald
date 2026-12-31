using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using BinaryOp = Hearth.Kindling.Grammar.BinaryOp;
using UnaryOp = Hearth.Kindling.Grammar.UnaryOp;

namespace Hearth.Kernel.Embers;

/// <summary>Turns a typed tree into a chunk for the VM. The tree is already typed, so every instruction knows its operands.</summary>
internal static class ChunkCompiler
{
    public static Chunk Compile(TExpr tree, string name)
    {
        var builder = new ChunkBuilder();
        Emit(tree, builder);
        builder.Emit(OpCode.Return, 1, 0, tree.At);
        return builder.Finish(name);
    }

    private static void Emit(TExpr tree, ChunkBuilder b)
    {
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
                        b.Push(OpCode.LoadNone, 0, 0, constant.At);
                        break;
                    default:
                        b.Push(OpCode.LoadV, b.Value(constant.Value), 0, constant.At);
                        break;
                }

                break;

            case TLoad load:
                b.Push(OpCode.LoadVar, load.Variable.Index, 0, load.At);
                break;
            case TDelay delay:
                b.Push(OpCode.LoadNode, delay.Spec.Index, 0, delay.At);
                break;
            case TMember member:
                Emit(member.Target, b);
                b.Op(OpCode.MemberF, Component(member.Target.Type, member.Name), 0, member.At, pops: 1);
                break;
            case TCall call:
                foreach (var argument in call.Arguments)
                {
                    Emit(argument, b);
                }

                b.Op(OpCode.CallBuiltin, (int)call.BuiltIn, call.Arguments.Count, call.At, pops: call.Arguments.Count);
                break;
            case TUnary { Op: UnaryOp.Negate } negate:
                Emit(negate.Operand, b);
                b.Op(negate.Type.Kind == FieldKind.Int ? OpCode.NegI : OpCode.NegF, 0, 0, negate.At, pops: 1);
                break;
            case TUnary not:
                Emit(not.Operand, b);
                b.Op(OpCode.Not, 0, 0, not.At, pops: 1);
                break;
            case TBinary binary:
                Binary(binary, b);
                break;
            case TConditional conditional:
                Emit(conditional.Condition, b);
                var otherwise = b.Jump(OpCode.JumpIfFalse, conditional.At);
                b.Op(OpCode.Pop, 0, 0, conditional.At, pops: 1);
                Emit(conditional.Then, b);
                var end = b.Jump(OpCode.Jump, conditional.At);
                b.Patch(otherwise);
                b.Op(OpCode.Pop, 0, 0, conditional.At, pops: 1);
                Emit(conditional.Else, b);
                b.Patch(end);
                break;
            case TConvert convert:
                Emit(convert.Operand, b);
                b.Op(OpCode.IntToFloat, 0, 0, convert.At, pops: 1);
                break;
            default:
                throw new InvalidOperationException($"A {tree.GetType().Name} does not compile into a chunk.");
        }
    }

    private static void Binary(TBinary binary, ChunkBuilder b)
    {
        switch (binary.Op)
        {
            case BinaryOp.And or BinaryOp.Or:
                // Short-circuit: the first operand's answer is kept when it settles the result.
                Emit(binary.Left, b);
                var end = b.Jump(binary.Op == BinaryOp.And ? OpCode.JumpIfFalse : OpCode.JumpIfTrue, binary.At);
                b.Op(OpCode.Pop, 0, 0, binary.At, pops: 1);
                Emit(binary.Right, b);
                b.Patch(end);
                return;

            case BinaryOp.Equal or BinaryOp.NotEqual or BinaryOp.Less or BinaryOp.Greater or BinaryOp.LessEqual or BinaryOp.GreaterEqual:
                Emit(binary.Left, b);
                Emit(binary.Right, b);
                b.Op(Comparison(binary.Op, binary.Left.Type), 0, 0, binary.At, pops: 2);
                if (binary.Op == BinaryOp.NotEqual)
                {
                    b.Op(OpCode.Not, 0, 0, binary.At, pops: 1);
                }

                return;
        }

        Emit(binary.Left, b);
        Emit(binary.Right, b);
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
