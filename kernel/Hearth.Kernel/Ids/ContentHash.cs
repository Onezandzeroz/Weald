using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace Hearth.Kernel.Ids;

/// <summary>
/// A SHA-256 content hash: the identity of a canonical form. Used for structure hashes, schema
/// fingerprints and asset addresses. The text form is 64 lowercase hexadecimal characters.
/// </summary>
public readonly struct ContentHash : IEquatable<ContentHash>, IComparable<ContentHash>, ISpanFormattable, IFormattable, ISpanParsable<ContentHash>, IParsable<ContentHash>
{
    public const int Size = 32;

    public const int TextLength = 64;

    private readonly ulong _a;

    private readonly ulong _b;

    private readonly ulong _c;

    private readonly ulong _d;

    private ContentHash(ulong a, ulong b, ulong c, ulong d)
    {
        _a = a;
        _b = b;
        _c = c;
        _d = d;
    }

    public static ContentHash Empty => default;

    public bool IsEmpty => (_a | _b | _c | _d) == 0UL;

    public static ContentHash Of(ReadOnlySpan<byte> bytes) => FromDigest(SHA256.HashData(bytes));

    public static ContentHash Of(string text) => Of(System.Text.Encoding.UTF8.GetBytes(text));

    /// <summary>Builds a hash from a 32-byte digest, such as one read from a record.</summary>
    public static ContentHash FromDigest(ReadOnlySpan<byte> digest)
    {
        if (digest.Length != Size)
        {
            throw new ArgumentException($"A SHA-256 digest is {Size} bytes, got {digest.Length}.", nameof(digest));
        }

        return new ContentHash(
            BinaryPrimitives.ReadUInt64BigEndian(digest),
            BinaryPrimitives.ReadUInt64BigEndian(digest[8..]),
            BinaryPrimitives.ReadUInt64BigEndian(digest[16..]),
            BinaryPrimitives.ReadUInt64BigEndian(digest[24..]));
    }

    public byte[] ToBytes()
    {
        var bytes = new byte[Size];
        WriteBytes(bytes);
        return bytes;
    }

    public void WriteBytes(Span<byte> destination)
    {
        BinaryPrimitives.WriteUInt64BigEndian(destination, _a);
        BinaryPrimitives.WriteUInt64BigEndian(destination[8..], _b);
        BinaryPrimitives.WriteUInt64BigEndian(destination[16..], _c);
        BinaryPrimitives.WriteUInt64BigEndian(destination[24..], _d);
    }

    /// <summary>
    /// The address used on the presentation contract, where an asset is named by the first 16 bytes
    /// of its digest. A 128-bit prefix is as collision-free as the full digest in practice.
    /// </summary>
    public UInt128 ToPresentationAddress() => new(_a, _b);

    public static ContentHash FromPresentationAddress(UInt128 address)
    {
        Span<byte> digest = stackalloc byte[Size];
        BinaryPrimitives.WriteUInt64BigEndian(digest, (ulong)(address >> 64));
        BinaryPrimitives.WriteUInt64BigEndian(digest[8..], (ulong)address);
        return FromDigest(digest);
    }

    public static ContentHash Parse(string text) => Parse(text.AsSpan(), null);

    public static ContentHash Parse(string text, IFormatProvider? provider) => Parse(text.AsSpan(), provider);

    public static bool TryParse(string? text, IFormatProvider? provider, out ContentHash hash) => TryParse(text.AsSpan(), provider, out hash);

    public static ContentHash Parse(ReadOnlySpan<char> text, IFormatProvider? provider) =>
        TryParse(text, provider, out var hash)
            ? hash
            : throw new FormatException($"A content hash is 64 hexadecimal characters, got \"{text}\".");

    public static bool TryParse(string? text, out ContentHash hash) => TryParse(text.AsSpan(), null, out hash);

    public static bool TryParse(ReadOnlySpan<char> text, IFormatProvider? provider, out ContentHash hash)
    {
        hash = default;
        if (text.Length != TextLength)
        {
            return false;
        }

        Span<byte> digest = stackalloc byte[Size];
        for (var i = 0; i < Size; i++)
        {
            var high = HexValue(text[i * 2]);
            var low = HexValue((i * 2) + 1 < text.Length ? text[(i * 2) + 1] : '\0');
            if (high < 0 || low < 0)
            {
                return false;
            }

            digest[i] = (byte)((high << 4) | low);
        }

        hash = FromDigest(digest);
        return true;
    }

    private static int HexValue(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        _ => -1,
    };

    public int CompareTo(ContentHash other)
    {
        if (_a != other._a)
        {
            return _a.CompareTo(other._a);
        }

        if (_b != other._b)
        {
            return _b.CompareTo(other._b);
        }

        return _c != other._c ? _c.CompareTo(other._c) : _d.CompareTo(other._d);
    }

    public bool Equals(ContentHash other) => _a == other._a && _b == other._b && _c == other._c && _d == other._d;

    public override bool Equals(object? obj) => obj is ContentHash other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(_a, _b, _c, _d);

    public static bool operator ==(ContentHash left, ContentHash right) => left.Equals(right);

    public static bool operator !=(ContentHash left, ContentHash right) => !left.Equals(right);

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        charsWritten = 0;
        if (destination.Length < TextLength)
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[Size];
        WriteBytes(bytes);
        const string digits = "0123456789abcdef";
        foreach (var b in bytes)
        {
            destination[charsWritten++] = digits[b >> 4];
            destination[charsWritten++] = digits[b & 0xF];
        }

        return true;
    }

    public override string ToString() => string.Create(TextLength, this, static (span, hash) => hash.TryFormat(span, out _, default, null));

    public string ToString(string? format, IFormatProvider? provider) => ToString();

    /// <summary>The first twelve characters, for logs and lists where the full hash is in reach.</summary>
    public string ToShortString() => ToString()[..12];
}
