using System.Buffers.Binary;
using System.Globalization;

namespace Hearth.Kernel.Ids;

/// <summary>
/// The permanent identity of every element in a world: entities, components and relations.
/// The upper 48 bits hold milliseconds since the Unix epoch and the low 80 bits are random, so ids
/// order by creation time, are minted without coordination, and survive save, load and re-import.
/// The text form is 32 lowercase hexadecimal characters.
/// </summary>
public readonly struct ElementId : IEquatable<ElementId>, IComparable<ElementId>, ISpanFormattable, IFormattable, ISpanParsable<ElementId>, IParsable<ElementId>
{
    public const int TextLength = 32;

    private const int HalfLength = 16;

    private static readonly object Gate = new();

    private static ulong _lastUpper;

    private static ulong _lastLower;

    public ElementId(ulong upper, ulong lower)
    {
        Upper = upper;
        Lower = lower;
    }

    /// <summary>The high 64 bits: 48 bits of timestamp then 16 random bits.</summary>
    public ulong Upper { get; }

    /// <summary>The low 64 random bits.</summary>
    public ulong Lower { get; }

    public static ElementId Empty => default;

    public static IComparer<ElementId> ComparerInstance { get; } = Comparer<ElementId>.Default;

    public bool IsEmpty => Upper == 0UL && Lower == 0UL;

    /// <summary>Milliseconds since the Unix epoch at mint time.</summary>
    public long TimestampMillis => (long)(Upper >> 16);

    /// <summary>
    /// Mints a new id. Ids from one process are strictly increasing even when the clock steps back
    /// or two mints land in the same millisecond, which keeps chronicles and logs readable in order.
    /// </summary>
    public static ElementId New()
    {
        var random = Random.Shared;
        var milliseconds = (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() & 0xFFFF_FFFF_FFFFUL;
        var upper = (milliseconds << 16) | (ulong)(uint)random.Next(0, 1 << 16);
        var lower = (ulong)random.NextInt64(long.MinValue, long.MaxValue);

        lock (Gate)
        {
            if (upper < _lastUpper || (upper == _lastUpper && lower <= _lastLower))
            {
                if (_lastLower == ulong.MaxValue)
                {
                    upper = _lastUpper + 1;
                    lower = 0;
                }
                else
                {
                    upper = _lastUpper;
                    lower = _lastLower + 1;
                }
            }

            _lastUpper = upper;
            _lastLower = lower;
        }

        return new ElementId(upper, lower);
    }

    /// <summary>An id from an existing timestamp, used by tests and by importers that preserve creation order.</summary>
    public static ElementId FromTimestamp(long timestampMillis, ulong randomLow64, ushort randomHigh16 = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(timestampMillis);
        return new ElementId(((ulong)timestampMillis & 0xFFFF_FFFF_FFFFUL) << 16 | randomHigh16, randomLow64);
    }

    /// <summary>Big-endian bytes, so byte order equals sort order.</summary>
    public byte[] ToBytes()
    {
        var bytes = new byte[16];
        WriteBytes(bytes);
        return bytes;
    }

    public void WriteBytes(Span<byte> destination)
    {
        BinaryPrimitives.WriteUInt64BigEndian(destination, Upper);
        BinaryPrimitives.WriteUInt64BigEndian(destination[8..], Lower);
    }

    public static ElementId FromBytes(ReadOnlySpan<byte> source) => new(
        BinaryPrimitives.ReadUInt64BigEndian(source),
        BinaryPrimitives.ReadUInt64BigEndian(source[8..]));

    public static ElementId Parse(string text) => Parse(text.AsSpan(), null);

    public static ElementId Parse(string text, IFormatProvider? provider) => Parse(text.AsSpan(), provider);

    public static bool TryParse(string? text, IFormatProvider? provider, out ElementId id) => TryParse(text.AsSpan(), provider, out id);

    public static ElementId Parse(ReadOnlySpan<char> text, IFormatProvider? provider) =>
        TryParse(text, provider, out var id) ? id : throw new FormatException($"An element id is 32 hexadecimal characters, got \"{text}\".");

    public static bool TryParse(string? text, out ElementId id) => TryParse(text.AsSpan(), null, out id);

    public static bool TryParse(ReadOnlySpan<char> text, IFormatProvider? provider, out ElementId id)
    {
        id = default;
        if (text.Length != TextLength)
        {
            return false;
        }

        if (!ulong.TryParse(text[..HalfLength], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var upper)
            || !ulong.TryParse(text[HalfLength..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var lower))
        {
            return false;
        }

        id = new ElementId(upper, lower);
        return true;
    }

    public int CompareTo(ElementId other) => Upper != other.Upper ? Upper.CompareTo(other.Upper) : Lower.CompareTo(other.Lower);

    public bool Equals(ElementId other) => Upper == other.Upper && Lower == other.Lower;

    public override bool Equals(object? obj) => obj is ElementId other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Upper, Lower);

    public static bool operator ==(ElementId left, ElementId right) => left.Equals(right);

    public static bool operator !=(ElementId left, ElementId right) => !left.Equals(right);

    public static bool operator <(ElementId left, ElementId right) => left.CompareTo(right) < 0;

    public static bool operator >(ElementId left, ElementId right) => left.CompareTo(right) > 0;

    public static bool operator <=(ElementId left, ElementId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(ElementId left, ElementId right) => left.CompareTo(right) >= 0;

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        charsWritten = 0;
        if (destination.Length < TextLength)
        {
            return false;
        }

        if (!Upper.TryFormat(destination[..HalfLength], out var upperWritten, "x16", CultureInfo.InvariantCulture)
            || !Lower.TryFormat(destination[HalfLength..], out var lowerWritten, "x16", CultureInfo.InvariantCulture))
        {
            charsWritten = 0;
            return false;
        }

        charsWritten = upperWritten + lowerWritten;
        return true;
    }

    public override string ToString() => string.Create(TextLength, this, static (span, id) => id.TryFormat(span, out _, default, null));

    public string ToString(string? format, IFormatProvider? provider) => ToString();

    /// <summary>The first eight characters, for logs and lists where the full id is in reach.</summary>
    public string ToShortString() => ToString()[..8];
}
