using System.Runtime.InteropServices;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Vm;

/// <summary>The kind of value a slot holds. It mirrors <see cref="FieldKind"/> with <see cref="None"/> for no value.</summary>
public enum SlotKind : byte
{
    None,
    Bool,
    Int,
    Float,
    String,
    Enum,
    Color,
    Vector,
    Quaternion,
    Angle,
    Duration,
    Time,
    Asset,
    Ref,
    List,
    Map,
    Set,
    Raw,

    /// <summary>An error caught by a recover block. The slot holds the kernel's error.</summary>
    Error,

    /// <summary>An array or a bag: a compound kind, held as the kernel's value. Appended so no kind's number moves.</summary>
    Array,

    Bag,
}

/// <summary>
/// One value on the VM's stack or in a frame. Numbers, angles, durations and times are unboxed in the
/// slot's own bytes; a reference keeps its element id in the same bytes; a string or a compound value
/// is held by reference. A slot is 32 bytes and never allocates by itself.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 32)]
public struct Slot
{
    [FieldOffset(0)]
    public SlotKind Kind;

    [FieldOffset(4)]
    private byte _bool;

    /// <summary>A float, an angle in radians, a duration in seconds or a time in seconds.</summary>
    [FieldOffset(8)]
    public double F;

    [FieldOffset(8)]
    public long I;

    /// <summary>The high half of a reference's element id.</summary>
    [FieldOffset(8)]
    public ulong Upper;

    /// <summary>The low half of a reference's element id.</summary>
    [FieldOffset(16)]
    public ulong Lower;

    /// <summary>A string, or the kernel's value for a compound kind such as a vector.</summary>
    [FieldOffset(24)]
    public object? O;

    public static Slot None => default;

    public static Slot Of(bool value) => new() { Kind = SlotKind.Bool, _bool = value ? (byte)1 : (byte)0 };

    public static Slot Of(long value) => new() { Kind = SlotKind.Int, I = value };

    public static Slot Of(string value) => new() { Kind = SlotKind.String, O = value };

    public static Slot Float(double value) => new() { Kind = SlotKind.Float, F = value };

    /// <summary>A number of a unit kind: an angle in radians, a duration or a time in seconds.</summary>
    public static Slot Number(SlotKind kind, double value) => new() { Kind = kind, F = value };

    public static Slot Of(ElementId target) => new() { Kind = SlotKind.Ref, Upper = target.Upper, Lower = target.Lower };

    public static Slot Of(Hearth.Kernel.Errors.HearthError error) => new() { Kind = SlotKind.Error, O = error };

    public static Slot Of(Value value)
    {
        switch (value)
        {
            case BoolValue b:
                return Of(b.Item);
            case IntValue i:
                return Of(i.Item);
            case FloatValue f:
                return Float(f.Item);
            case StringValue s:
                return Of(s.Item);
            case AngleValue a:
                return Number(SlotKind.Angle, a.Radians);
            case DurationValue d:
                return Number(SlotKind.Duration, d.Seconds);
            case TimeValue t:
                return Number(SlotKind.Time, t.Seconds);
            case RefValue r:
                return r.IsNone ? new Slot { Kind = SlotKind.Ref } : Of(r.Target);
            default:
                return new Slot { Kind = KindOf(value.Kind), O = value };
        }
    }

    /// <summary>The slot kind that holds a value kind. The two lists match member for member.</summary>
    public static SlotKind KindOf(FieldKind kind) => kind switch
    {
        FieldKind.Bool => SlotKind.Bool,
        FieldKind.Int => SlotKind.Int,
        FieldKind.Float => SlotKind.Float,
        FieldKind.String => SlotKind.String,
        FieldKind.Enum => SlotKind.Enum,
        FieldKind.Color => SlotKind.Color,
        FieldKind.Vector => SlotKind.Vector,
        FieldKind.Quaternion => SlotKind.Quaternion,
        FieldKind.Duration => SlotKind.Duration,
        FieldKind.Angle => SlotKind.Angle,
        FieldKind.Time => SlotKind.Time,
        FieldKind.Asset => SlotKind.Asset,
        FieldKind.Ref => SlotKind.Ref,
        FieldKind.List => SlotKind.List,
        FieldKind.Map => SlotKind.Map,
        FieldKind.Set => SlotKind.Set,
        FieldKind.Array => SlotKind.Array,
        FieldKind.Bag => SlotKind.Bag,
        _ => SlotKind.Raw,
    };

    public bool AsBool => _bool != 0;

    public ElementId AsRef => new(Upper, Lower);

    public bool IsNoneRef => Kind == SlotKind.Ref && Upper == 0UL && Lower == 0UL;

    /// <summary>The slot as a kernel value. Compound values are returned as held; the rest are built.</summary>
    public Value ToValue() => Kind switch
    {
        SlotKind.Bool => new BoolValue(AsBool),
        SlotKind.Int => new IntValue(I),
        SlotKind.Float => new FloatValue(F),
        SlotKind.String => new StringValue((string)O!),
        SlotKind.Angle => new AngleValue(F),
        SlotKind.Duration => new DurationValue(F),
        SlotKind.Time => new TimeValue(F),
        SlotKind.Ref => IsNoneRef ? RefValue.None : new RefValue(AsRef),
        _ => (Value)O!,
    };

    public string? AsString => O as string;

    /// <summary>Whether two slots hold the same value, by the kernel's value equality for compound kinds.</summary>
    public bool SameAs(in Slot other)
    {
        if (Kind != other.Kind)
        {
            return false;
        }

        return Kind switch
        {
            SlotKind.None => true,
            SlotKind.Bool => _bool == other._bool,
            SlotKind.Int => I == other.I,
            SlotKind.Float or SlotKind.Angle or SlotKind.Duration or SlotKind.Time => BitConverter.DoubleToUInt64Bits(F) == BitConverter.DoubleToUInt64Bits(other.F),
            SlotKind.Ref => Upper == other.Upper && Lower == other.Lower,
            SlotKind.String => string.Equals(AsString, other.AsString, StringComparison.Ordinal),
            SlotKind.Error => O is null ? other.O is null : O.Equals(other.O),
            _ => O is null ? other.O is null : O.Equals(other.O),
        };
    }

    public override string ToString() => Kind switch
    {
        SlotKind.None => "none",
        SlotKind.Bool => AsBool ? "true" : "false",
        SlotKind.Error => ((Hearth.Kernel.Errors.HearthError)O!).ToString(),
        _ => ToValue().ToJson(),
    };
}
