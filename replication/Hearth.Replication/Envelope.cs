using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace Hearth.Replication;

public enum Channel : byte
{
    Content = 0,
    Stream = 1,
    Intent = 2,
    Control = 3,
}

public enum FrameKind : byte
{
    Hello = 0,
    Welcome = 1,
    Refused = 2,
    Snapshot = 3,
    RangeRequest = 4,
    RangeReply = 5,
    Batch = 8,
    Stream = 16,
    Intent = 24,
}

[Flags]
public enum FrameFlags : byte
{
    None = 0,
    Compressed = 1,
}

/// <summary>What a reader may report. Codes are the kernel's HearthError codes by name; the wire format does not link the kernel to say so.</summary>
public enum ReadFault : byte
{
    None,
    TooShort,
    Version,
    UnknownChannel,
    UnknownKind,
    LengthBeyondBytes,
    TooLarge,
    ReservedFlag,
    NotImplemented,
    TruncatedEvent,
}

/// <summary>
/// One frame on any replication channel: a 32-byte header and a payload. A frame never carries
/// kernel types; ids and values travel as bytes so a participant in any language can read it.
/// </summary>
public sealed record Frame(Channel Channel, FrameKind Kind, FrameFlags Flags, ulong Sequence, ulong Ack, ulong Tick, ReadOnlyMemory<byte> Payload)
{
    public const byte CurrentVersion = 0;

    public const int HeaderLength = 1 + 1 + 1 + 1 + 8 + 8 + 8 + 4;

    /// <summary>A payload longer than this is refused without being read.</summary>
    public const int MaxPayload = 16 * 1024 * 1024;

    public int ByteLength => HeaderLength + Payload.Length;

    public byte[] ToArray()
    {
        var bytes = new byte[ByteLength];
        Write(bytes);
        return bytes;
    }

    public void Write(Span<byte> destination)
    {
        if (Payload.Length > MaxPayload)
        {
            throw new InvalidOperationException($"A frame carries at most {MaxPayload} bytes.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, ByteLength);
        destination[0] = CurrentVersion;
        destination[1] = (byte)Channel;
        destination[2] = (byte)Kind;
        destination[3] = (byte)Flags;
        BinaryPrimitives.WriteUInt64LittleEndian(destination[4..], Sequence);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[12..], Ack);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[20..], Tick);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[28..], (uint)Payload.Length);
        Payload.Span.CopyTo(destination[HeaderLength..]);
    }

    /// <summary>Reads a frame. Everything received is hostile: every check happens before any payload byte is touched.</summary>
    public static bool TryRead(ReadOnlySpan<byte> source, out Frame frame, out ReadFault fault, out string? error)
    {
        frame = null!;
        error = null;
        if (source.Length < HeaderLength)
        {
            fault = ReadFault.TooShort;
            error = $"Frame is {source.Length} bytes, shorter than the {HeaderLength}-byte header.";
            return false;
        }

        if (source[0] != CurrentVersion)
        {
            fault = ReadFault.Version;
            error = $"Frame version {source[0]} is not supported; this protocol is version {CurrentVersion}.";
            return false;
        }

        var channel = (Channel)source[1];
        if (channel is not (Channel.Content or Channel.Stream or Channel.Intent or Channel.Control))
        {
            fault = ReadFault.UnknownChannel;
            error = $"Channel {(byte)channel} is not one of the four this protocol defines.";
            return false;
        }

        var kind = (FrameKind)source[2];
        if (!Enum.IsDefined(kind))
        {
            fault = ReadFault.UnknownKind;
            error = $"Frame kind {(byte)kind} is not defined.";
            return false;
        }

        var flags = (FrameFlags)source[3];
        if ((flags & ~FrameFlags.Compressed) != 0)
        {
            fault = ReadFault.ReservedFlag;
            error = $"Flags {(byte)flags} use bits reserved for a later version.";
            return false;
        }

        var sequence = BinaryPrimitives.ReadUInt64LittleEndian(source[4..]);
        var ack = BinaryPrimitives.ReadUInt64LittleEndian(source[12..]);
        var tick = BinaryPrimitives.ReadUInt64LittleEndian(source[20..]);
        var length = BinaryPrimitives.ReadUInt32LittleEndian(source[28..]);
        if (length > MaxPayload)
        {
            fault = ReadFault.TooLarge;
            error = $"Payload of {length} bytes is over the {MaxPayload}-byte limit.";
            return false;
        }

        if (HeaderLength + length > (uint)source.Length)
        {
            fault = ReadFault.LengthBeyondBytes;
            error = $"Header names {length} payload bytes but only {source.Length - HeaderLength} arrived.";
            return false;
        }

        if (kind is FrameKind.Stream or FrameKind.Intent)
        {
            // Defined so a v0 reader can refuse them by name rather than guess.
            fault = ReadFault.NotImplemented;
            error = $"Frame kind {kind} is defined for a later version; version {CurrentVersion} does not carry it.";
            return false;
        }

        if (flags.HasFlag(FrameFlags.Compressed))
        {
            fault = ReadFault.NotImplemented;
            error = "Compressed payloads are defined for a later version.";
            return false;
        }

        frame = new Frame(channel, kind, flags, sequence, ack, tick, source.Slice(HeaderLength, (int)length).ToArray());
        fault = ReadFault.None;
        return true;
    }
}

/// <summary>
/// The encoding of one chronicle event inside a batch payload. Ids are 128-bit; values are their
/// canonical JSON as bytes, so the kernel's own encoding crosses unchanged.
/// </summary>
public sealed record EventFrame(ulong Sequence, ulong Tick, UInt128 Actor, uint Layer, EventOp Op, UInt128 Target, uint FieldId, ReadOnlyMemory<byte> Before, ReadOnlyMemory<byte> After, ReadOnlyMemory<byte> Note, UInt128 Batch)
{
    public int ByteLength => 8 + 8 + 16 + 4 + 1 + 16 + 4 + 2 + Before.Length + 2 + After.Length + 2 + Note.Length + 16;

    public void Write(Span<byte> destination)
    {
        Check("before", Before); Check("after", After); Check("note", Note);
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, ByteLength);
        BinaryPrimitives.WriteUInt64LittleEndian(destination, Sequence);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[8..], Tick);
        Write128(destination[16..], Actor);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[32..], Layer);
        destination[36] = (byte)Op;
        Write128(destination[37..], Target);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[53..], FieldId);
        var p = 57;
        p += WriteBytes(destination[p..], Before);
        p += WriteBytes(destination[p..], After);
        p += WriteBytes(destination[p..], Note);
        Write128(destination[p..], Batch);
    }

    /// <summary>Writes to a new buffer; used where the length is not known in advance.</summary>
    public byte[] ToArray()
    {
        var bytes = new byte[ByteLength];
        Write(bytes);
        return bytes;
    }

    /// <summary>Reads one event from the start of the span and reports how many bytes it took.</summary>
    public static bool TryRead(ReadOnlySpan<byte> source, out EventFrame frame, out int consumed, out string? error)
    {
        frame = null!;
        consumed = 0;
        error = null;
        const int fixedLength = 57;
        if (source.Length < fixedLength)
        {
            error = $"An event is at least {fixedLength} bytes; {source.Length} arrived.";
            return false;
        }

        if (!Enum.IsDefined((EventOp)source[36]))
        {
            error = $"Event op {source[36]} is not defined.";
            return false;
        }

        var p = fixedLength;
        string? faultText = null;
        if (!Take(source, ref p, out var before, ref faultText) || !Take(source, ref p, out var after, ref faultText) || !Take(source, ref p, out var note, ref faultText))
        {
            error = faultText;
            return false;
        }

        if (p + 16 > source.Length)
        {
            error = "An event ends before its batch id is complete.";
            return false;
        }

        var batch = Read128(source[p..]);
        p += 16;
        frame = new EventFrame(
            BinaryPrimitives.ReadUInt64LittleEndian(source),
            BinaryPrimitives.ReadUInt64LittleEndian(source[8..]),
            Read128(source[16..]),
            BinaryPrimitives.ReadUInt32LittleEndian(source[32..]),
            (EventOp)source[36],
            Read128(source[37..]),
            BinaryPrimitives.ReadUInt32LittleEndian(source[53..]),
            before, after, note, batch);
        consumed = p;
        return true;
    }

    /// <summary>Reads every event in a batch payload. The whole batch is refused if any event is malformed: a partial batch is never applied.</summary>
    public static bool TryReadAll(ReadOnlySpan<byte> payload, out IReadOnlyList<EventFrame> events, out string? error)
    {
        var list = new List<EventFrame>();
        while (payload.Length > 0)
        {
            if (!TryRead(payload, out var frame, out var consumed, out error))
            {
                events = [];
                return false;
            }

            list.Add(frame);
            payload = payload[consumed..];
        }

        events = list;
        error = null;
        return true;
    }

    private static int WriteBytes(Span<byte> destination, ReadOnlyMemory<byte> bytes)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(destination, (ushort)bytes.Length);
        bytes.Span.CopyTo(destination[2..]);
        return 2 + bytes.Length;
    }

    private static bool Take(ReadOnlySpan<byte> source, ref int position, out byte[] value, ref string? error)
    {
        value = [];
        if (position + 2 > source.Length)
        {
            error = "An event ends before its lengths are complete.";
            return false;
        }

        var length = BinaryPrimitives.ReadUInt16LittleEndian(source[position..]);
        position += 2;
        if (position + length > source.Length)
        {
            error = $"An event wants {length} more bytes but {source.Length - position} remain.";
            return false;
        }

        value = source.Slice(position, length).ToArray();
        position += length;
        return true;
    }

    private static void Check(string name, ReadOnlyMemory<byte> bytes)
    {
        if (bytes.Length > ushort.MaxValue)
        {
            throw new InvalidOperationException($"An event's {name} is at most {ushort.MaxValue} bytes; send larger values by the asset path.");
        }
    }

    private static void Write128(Span<byte> destination, UInt128 value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(destination, (ulong)value);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[8..], (ulong)(value >> 64));
    }

    private static UInt128 Read128(ReadOnlySpan<byte> source) => new(BinaryPrimitives.ReadUInt64LittleEndian(source[8..]), BinaryPrimitives.ReadUInt64LittleEndian(source));
}

public enum EventOp : byte
{
    SetField = 0,
    AddEntity = 1,
    RemoveEntity = 2,
    AddComponent = 3,
    RemoveComponent = 4,
    Notice = 5,
}

/// <summary>Builds and reads the JSON control payloads. Field names are fixed by the spec.</summary>
public static class Control
{
    public static byte[] Hello(string role, string build, IReadOnlyDictionary<string, string> schemas, IEnumerable<string> capabilities, ulong lastApplied = 0) =>
        Encoding.UTF8.GetBytes(HearthJson.WriteObject(w =>
        {
            w.WriteNumber("protocol", Frame.CurrentVersion);
            w.WriteString("role", role);
            w.WriteString("build", build);
            w.WriteNumber("lastApplied", lastApplied);
            w.WritePropertyName("schemas");
            w.WriteStartObject();
            foreach (var (name, fingerprint) in schemas.OrderBy(static kv => kv.Key, StringComparer.Ordinal))
            {
                w.WriteString(name, fingerprint);
            }

            w.WriteEndObject();
            w.WritePropertyName("capabilities");
            w.WriteStartArray();
            foreach (var capability in capabilities)
            {
                w.WriteStringValue(capability);
            }

            w.WriteEndArray();
        }));

    public static byte[] Welcome(bool accepted, string minBuild, ulong tick, ulong chronicleFirst, ulong chronicleLast, IReadOnlyDictionary<string, string> schemas) =>
        Encoding.UTF8.GetBytes(HearthJson.WriteObject(w =>
        {
            w.WriteNumber("protocol", Frame.CurrentVersion);
            w.WriteBoolean("accepted", accepted);
            w.WriteString("minBuild", minBuild);
            w.WriteNumber("tick", tick);
            w.WritePropertyName("chronicle");
            w.WriteStartObject();
            w.WriteNumber("first", chronicleFirst);
            w.WriteNumber("last", chronicleLast);
            w.WriteEndObject();
            w.WritePropertyName("schemas");
            w.WriteStartObject();
            foreach (var (name, fingerprint) in schemas.OrderBy(static kv => kv.Key, StringComparer.Ordinal))
            {
                w.WriteString(name, fingerprint);
            }

            w.WriteEndObject();
        }));

    public static byte[] Refused(string code, string message, string minBuild) =>
        Encoding.UTF8.GetBytes(HearthJson.WriteObject(w =>
        {
            w.WriteString("code", code);
            w.WriteString("message", message);
            w.WriteString("minBuild", minBuild);
        }));

    /// <summary>Reads a control payload's named members. Unknown members are ignored, as the versioning rule requires.</summary>
    public static ControlFields Read(ReadOnlySpan<byte> payload)
    {
        using var document = System.Text.Json.JsonDocument.Parse(payload.ToArray());
        var root = document.RootElement;
        string? Str(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.String ? v.GetString() : null;
        ulong Num(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.Number && v.TryGetUInt64(out var n) ? n : 0;
        bool? Bool(string name) => root.TryGetProperty(name, out var v) && v.ValueKind is System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False ? v.GetBoolean() : null;
        var schemas = new Dictionary<string, string>(StringComparer.Ordinal);
        if (root.TryGetProperty("schemas", out var s) && s.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            foreach (var p in s.EnumerateObject())
            {
                schemas[p.Name] = p.Value.GetString() ?? string.Empty;
            }
        }

        ulong? first = null, last = null;
        if (root.TryGetProperty("chronicle", out var c) && c.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            first = c.TryGetProperty("first", out var f) ? f.GetUInt64() : null;
            last = c.TryGetProperty("last", out var l) ? l.GetUInt64() : null;
        }

        return new ControlFields(Str("role"), Str("build"), Num("lastApplied"), schemas, Str("code"), Str("message"), Str("minBuild"), Num("tick"), first, last, Bool("accepted"));
    }
}

public sealed record ControlFields(string? Role, string? Build, ulong LastApplied, IReadOnlyDictionary<string, string> Schemas, string? Code, string? Message, string? MinBuild, ulong Tick, ulong? ChronicleFirst, ulong? ChronicleLast, bool? Accepted);
