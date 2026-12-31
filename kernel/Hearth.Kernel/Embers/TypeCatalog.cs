using Hearth.Kernel.Errors;
using Hearth.Kernel.Values;
using UnaryOp = Hearth.Kindling.Grammar.UnaryOp;
using BinaryOp = Hearth.Kindling.Grammar.BinaryOp;

namespace Hearth.Kernel.Embers;

/// <summary>
/// The types Kindling names, and what arithmetic on them means. The catalogue is the schema's field
/// types plus the two Kindling adds, and every rule here is a rule of the Kindling specification.
/// </summary>
public static class TypeCatalog
{
    /// <summary>The canonical names, in the order the schema pack lists them.</summary>
    /// <summary>The type of a value whose type the checker is still inferring, such as a parameter before its first use that shows it.</summary>
    public static readonly FieldType Unknown = new() { Kind = FieldKind.Raw, TargetName = "?" };

    /// <summary>The type of a call that gives no value, such as <c>log(message)</c>.</summary>
    public static readonly FieldType Nothing = new() { Kind = FieldKind.Raw, TargetName = "nothing" };

    /// <summary>An error caught by <c>recover (e)</c>. It has a code and a message.</summary>
    public static readonly FieldType Error = new() { Kind = FieldKind.Raw, TargetName = "error" };

    public static readonly IReadOnlyList<string> Names = ["Bool", "Int", "Float", "String", "Color", "Vector", "Quaternion", "Angle", "Duration", "Time", "Resident"];

    public static bool TryParse(string name, out FieldType type)
    {
        type = name switch
        {
            "Bool" => FieldType.Bool,
            "Int" => FieldType.Int,
            "Float" => FieldType.Float,
            "String" => FieldType.String,
            "Color" => FieldType.Color,
            "Vector" => FieldType.Vector,
            "Quaternion" => FieldType.Quaternion,
            "Angle" => FieldType.Angle,
            "Duration" => FieldType.Duration,
            "Time" => FieldType.Time,
            "Resident" => FieldType.RefToResident(),
            "Entity" => FieldType.RefToEntity(),
            "Component" => FieldType.RefToComponent(),
            _ => FieldType.TryParse(name, out var parsed, out _) ? parsed : null!,
        };
        return type is not null;
    }

    /// <summary>The Kindling name of a type: one of the catalogue's, or the schema's canonical text.</summary>
    public static string NameOf(FieldType type) => type.Kind == FieldKind.Raw && type.TargetName is "?" or "nothing" or "error" ? type.TargetName : type.ToCanonicalString() switch
    {
        "bool" => "Bool",
        "int" => "Int",
        "float" => "Float",
        "string" => "String",
        "color" => "Color",
        "vector" => "Vector",
        "quaternion" => "Quaternion",
        "angle" => "Angle",
        "duration" => "Duration",
        "time" => "Time",
        "ref(resident)" => "Resident",
        "ref(entity)" => "Entity",
        "ref(component)" => "Component",
        var other => other,
    };

    public static bool IsNumeric(FieldType type) => type.Kind is FieldKind.Int or FieldKind.Float or FieldKind.Angle or FieldKind.Duration or FieldKind.Time;

    /// <summary>A float that carries what it measures.</summary>
    public static bool IsUnit(FieldType type) => type.Kind is FieldKind.Angle or FieldKind.Duration or FieldKind.Time;

    public static bool IsFloatFamily(FieldType type) => IsNumeric(type) && type.Kind != FieldKind.Int;

    /// <summary>An Int goes wherever a Float is wanted; nothing else converts.</summary>
    public static bool Widens(FieldType from, FieldType to) => from == to || (from.Kind == FieldKind.Int && to.Kind == FieldKind.Float);

    /// <summary>The value a field of a type starts with when none is declared.</summary>
    public static Value Zero(FieldType type) => type.Kind switch
    {
        FieldKind.Bool => new BoolValue(false),
        FieldKind.Int => new IntValue(0),
        FieldKind.Float => new FloatValue(0),
        FieldKind.String => new StringValue(string.Empty),
        FieldKind.Color => new ColorValue(0, 0, 0, 1),
        FieldKind.Vector => new VectorValue(0, 0, 0),
        FieldKind.Quaternion => QuaternionValue.Identity,
        FieldKind.Angle => new AngleValue(0),
        FieldKind.Duration => new DurationValue(0),
        FieldKind.Time => new TimeValue(0),
        FieldKind.Ref => RefValue.None,
        FieldKind.Enum => new EnumValue(string.Empty),
        _ => new RawValue("null"),
    };

    /// <summary>A component of a compound value that a member access reads, or null when there is none.</summary>
    public static FieldType? Member(FieldType target, string name)
    {
        if (target == FieldType.Vector && name is "x" or "y" or "z")
        {
            return FieldType.Float;
        }

        if (target == FieldType.Quaternion && name is "x" or "y" or "z" or "w")
        {
            return FieldType.Float;
        }

        if (target == FieldType.Color && name is "r" or "g" or "b" or "a")
        {
            return FieldType.Float;
        }

        if (target.IsResidentRef && name == "name")
        {
            return FieldType.String;
        }

        if (target == Error && name is "code" or "message")
        {
            return FieldType.String;
        }

        return null;
    }

    /// <summary>The type a member shows for a value whose type is not yet known: a component shows a compound, `name` a resident.</summary>
    public static FieldType? OwnerOf(string member) => member switch
    {
        "x" or "y" or "z" => FieldType.Vector,
        "w" => FieldType.Quaternion,
        "r" or "g" or "b" or "a" => FieldType.Color,
        "name" => FieldType.RefToResident(),
        "code" or "message" => Error,
        _ => null,
    };

    public static Result<FieldType> Unary(UnaryOp op, FieldType type, SourceSpan at)
    {
        if (op == UnaryOp.Not)
        {
            return type == FieldType.Bool ? FieldType.Bool : Fail($"`not` takes a Bool, and this is a {NameOf(type)}.", at, at, at);
        }

        return IsNumeric(type) ? type : Fail($"A minus sign takes a number, and this is a {NameOf(type)}.", at, at, at);
    }

    /// <summary>Whether one side is an Int and the other a Float, which compare and combine as Floats.</summary>
    private static bool MixedNumbers(FieldType left, FieldType right) =>
        (left.Kind == FieldKind.Int && right.Kind == FieldKind.Float) || (left.Kind == FieldKind.Float && right.Kind == FieldKind.Int);

    private static bool TimeWithDuration(FieldType left, FieldType right) =>
        (left == FieldType.Duration && right == FieldType.Time) || (left == FieldType.Time && right == FieldType.Duration);

    /// <summary>The type of a binary operation by the rules of the specification, or an error naming both operands.</summary>
    public static Result<FieldType> Binary(BinaryOp op, FieldType left, FieldType right, SourceSpan at, SourceSpan leftAt, SourceSpan rightAt)
    {
        var bothInt = left.Kind == FieldKind.Int && right.Kind == FieldKind.Int;
        var same = left == right;
        switch (op)
        {
            case BinaryOp.Add or BinaryOp.Subtract:
                if (bothInt || (same && (left.Kind == FieldKind.Float || IsUnit(left) || left == FieldType.Vector || left == FieldType.Color)))
                {
                    return left;
                }

                if (MixedNumbers(left, right))
                {
                    return FieldType.Float;
                }

                if (op == BinaryOp.Add && ((same && left == FieldType.String) || TimeWithDuration(left, right)))
                {
                    return left == FieldType.String ? FieldType.String : FieldType.Time;
                }

                if (op == BinaryOp.Subtract && left == FieldType.Time && (right == FieldType.Time || right == FieldType.Duration))
                {
                    return right == FieldType.Time ? FieldType.Duration : FieldType.Time;
                }

                break;

            case BinaryOp.Multiply:
                if (bothInt || MixedNumbers(left, right))
                {
                    return bothInt ? FieldType.Int : FieldType.Float;
                }

                if (same && (left.Kind == FieldKind.Float || left == FieldType.Color))
                {
                    return left;
                }

                // A unit or a compound takes a float on either side and keeps its kind.
                if (IsUnit(left) && right.Kind == FieldKind.Float || IsUnit(right) && left.Kind == FieldKind.Float)
                {
                    return IsUnit(left) ? left : right;
                }

                if (left == FieldType.Vector && right.Kind == FieldKind.Float || right == FieldType.Vector && left.Kind == FieldKind.Float
                    || left == FieldType.Color && right.Kind == FieldKind.Float || right == FieldType.Color && left.Kind == FieldKind.Float)
                {
                    return left.Kind == FieldKind.Float ? right : left;
                }

                break;

            case BinaryOp.Divide:
                if (bothInt || MixedNumbers(left, right))
                {
                    return bothInt ? FieldType.Int : FieldType.Float;
                }

                if (same && left.Kind == FieldKind.Float)
                {
                    return FieldType.Float;
                }

                if (IsUnit(left) && right.Kind == FieldKind.Float || same && (left == FieldType.Vector || left == FieldType.Color)
                    || (left == FieldType.Vector || left == FieldType.Color) && right.Kind == FieldKind.Float)
                {
                    return left;
                }

                // A unit over itself is a plain number: an angle over an angle is a ratio.
                if (same && IsUnit(left))
                {
                    return FieldType.Float;
                }

                break;

            case BinaryOp.Modulo:
                if (bothInt || MixedNumbers(left, right) || (same && left.Kind == FieldKind.Float))
                {
                    return bothInt ? FieldType.Int : FieldType.Float;
                }

                break;

            case BinaryOp.Equal or BinaryOp.NotEqual:
                if (same || MixedNumbers(left, right))
                {
                    return FieldType.Bool;
                }

                break;

            case BinaryOp.Less or BinaryOp.Greater or BinaryOp.LessEqual or BinaryOp.GreaterEqual:
                if ((same && (IsNumeric(left) || left == FieldType.String)) || MixedNumbers(left, right))
                {
                    return FieldType.Bool;
                }

                break;

            case BinaryOp.And or BinaryOp.Or:
                if (left == FieldType.Bool && right == FieldType.Bool)
                {
                    return FieldType.Bool;
                }

                break;
        }

        return Fail(Describe(op, left, right), at, leftAt, rightAt);
    }

    /// <summary>`a` or `an` before a type's name.</summary>
    private static string Article(FieldType type) => NameOf(type) is ['A' or 'E' or 'I' or 'O' or 'U', ..] ? "an" : "a";

    private static string Describe(BinaryOp op, FieldType left, FieldType right)
    {
        var a = Article(left);
        var an = Article(right);
        return op switch
        {
            BinaryOp.Add => $"{A(left)} {NameOf(left)} cannot be added to {Article(right)} {NameOf(right)}.",
            BinaryOp.Subtract => $"{A(left)} {NameOf(left)} cannot have {Article(right)} {NameOf(right)} subtracted.",
            BinaryOp.Multiply => $"{A(left)} {NameOf(left)} cannot be multiplied by {Article(right)} {NameOf(right)}.",
            BinaryOp.Divide => $"{A(left)} {NameOf(left)} cannot be divided by {Article(right)} {NameOf(right)}.",
            BinaryOp.Modulo => $"{A(left)} {NameOf(left)} has no remainder over {Article(right)} {NameOf(right)}.",
            BinaryOp.Equal => $"{A(left)} {NameOf(left)} cannot be compared for equality with {Article(right)} {NameOf(right)}.",
            BinaryOp.NotEqual => $"{A(left)} {NameOf(left)} cannot be compared for difference with {Article(right)} {NameOf(right)}.",
            BinaryOp.And => $"`and` takes Bools, and this has {Article(left)} {NameOf(left)} and {Article(right)} {NameOf(right)}.",
            BinaryOp.Or => $"`or` takes Bools, and this has {Article(left)} {NameOf(left)} and {Article(right)} {NameOf(right)}.",
            BinaryOp.Less => $"{A(left)} {NameOf(left)} cannot come before {Article(right)} {NameOf(right)}.",
            BinaryOp.Greater => $"{A(left)} {NameOf(left)} cannot come after {Article(right)} {NameOf(right)}.",
            BinaryOp.LessEqual => $"{A(left)} {NameOf(left)} cannot come before or at {Article(right)} {NameOf(right)}.",
            _ => $"{A(left)} {NameOf(left)} cannot come after or at {Article(right)} {NameOf(right)}.",
        };
    }

    private static string A(FieldType type) => Article(type) == "an" ? "An" : "A";

    private static HearthError Fail(string message, SourceSpan at, SourceSpan left, SourceSpan right) =>
        new HearthError(ErrorCode.ValidationFailed, message, Where(at), at)
            .WithDetail("left", $"line:{left.Line} column:{left.Column}")
            .WithDetail("right", $"line:{right.Line} column:{right.Column}");

    public static string Where(SourceSpan at) => $"line:{at.Line} column:{at.Column}";
}
