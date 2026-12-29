using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace Hearth.Presentation;

/// <summary>Flags on a render packet header.</summary>
[Flags]
public enum PacketFlags : ushort
{
    None = 0,

    /// <summary>The packet is a complete scene, not a delta. Senders set it on the first packet and after a renderer restart.</summary>
    FullReload = 1,

    /// <summary>Only poses changed. A renderer may skip every other list.</summary>
    PosesOnly = 2,

    /// <summary>Lights changed and cached lighting is stale.</summary>
    Relight = 4,
}

/// <summary>Flags on one draw.</summary>
[Flags]
public enum DrawFlags : byte
{
    None = 0,
    CastsShadow = 1,
    Transparent = 2,
    UiLayer = 4,
}

public enum LightKind : byte
{
    Directional = 0,
    Point = 1,
    Spot = 2,
}

public enum Device : byte
{
    Headset = 0,
    LeftHand = 1,
    RightHand = 2,
    Desktop = 3,
}

public enum InputKind : byte
{
    Connected = 0,
    Pose = 1,
    Button = 2,
    Axis = 3,
    Text = 4,
}

/// <summary>
/// One draw: an entity, its mesh and material by content address, and its world transform as twelve
/// floats in row-vector order. The three rows are the scaled basis vectors and the fourth is the
/// translation; a point maps as p' = p.B + t.
/// </summary>
public sealed record Draw(UInt128 EntityId, UInt128 MeshHash, UInt128 MaterialHash, float[] Transform, DrawFlags Flags)
{
    public const int ByteLength = 16 + 16 + 16 + (12 * 4) + 1;
}

public sealed record Light(UInt128 EntityId, LightKind Kind, float[] Position, float[] Direction, float[] Color, float Range, float Angle)
{
    public const int ByteLength = 16 + 1 + 12 + 12 + 12 + 4 + 4;
}

/// <summary>A bone's local transform for one animated body. Bone names arrive with the mesh, so the wire carries only the index.</summary>
public sealed record Pose(UInt128 EntityId, uint BoneId, float[] LocalRotation, float[] LocalPosition)
{
    public const int ByteLength = 16 + 4 + 16 + 12;
}

/// <summary>A panel raster the renderer samples, placed in a rectangle.</summary>
public sealed record UiTexture(UInt128 PanelId, UInt128 TextureHash, float[] Rect)
{
    public const int ByteLength = 16 + 16 + 16;
}

/// <summary>A particle system's emitters are reproduced by the renderer from the state hash; the position is all that travels per frame.</summary>
public sealed record ParticleState(UInt128 SystemId, UInt128 StateHash, float[] Position)
{
    public const int ByteLength = 16 + 16 + 12;
}

/// <summary>
/// One frame of a world as a renderer sees it: draw list, lights, poses, panel rasters and particle
/// positions. It never carries components, schemas or logic. Little-endian, packed, versioned on its
/// own. The header version is agreed when the renderer attaches: an added field is a minor change,
/// a removed field is a major one.
/// </summary>
public sealed record RenderPacket(
    ushort Version,
    ulong Frame,
    ulong Tick,
    byte ViewCount,
    PacketFlags Flags,
    IReadOnlyList<Draw> Draws,
    IReadOnlyList<Light> Lights,
    IReadOnlyList<Pose> Poses,
    IReadOnlyList<UiTexture> Ui,
    IReadOnlyList<ParticleState> Particles)
{
    public const ushort CurrentVersion = 1;

    public const int HeaderLength = 2 + 8 + 8 + 1 + 2 + 4 + 2 + 2 + 2 + 2;

    public const int MaxCount = 65_535;

    public int ByteLength =>
        HeaderLength
        + (Draws.Count * Draw.ByteLength)
        + (Lights.Count * Light.ByteLength)
        + (Poses.Count * Pose.ByteLength)
        + (Ui.Count * UiTexture.ByteLength)
        + (Particles.Count * ParticleState.ByteLength);

    public static RenderPacket Empty(ulong frame, ulong tick, byte viewCount = 1) =>
        new(CurrentVersion, frame, tick, viewCount, PacketFlags.None, [], [], [], [], []);

    public byte[] ToArray()
    {
        var bytes = new byte[ByteLength];
        Write(bytes);
        return bytes;
    }

    public void Write(Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, ByteLength);
        CheckCounts();
        var w = new Writer(destination);
        w.U16(Version);
        w.U64(Frame);
        w.U64(Tick);
        w.U8(ViewCount);
        w.U16((ushort)Flags);
        w.U32((uint)Draws.Count);
        w.U16((ushort)Lights.Count);
        w.U16((ushort)Poses.Count);
        w.U16((ushort)Ui.Count);
        w.U16((ushort)Particles.Count);
        foreach (var d in Draws)
        {
            w.U128(d.EntityId);
            w.U128(d.MeshHash);
            w.U128(d.MaterialHash);
            w.F32(d.Transform, 12);
            w.U8((byte)d.Flags);
        }

        foreach (var l in Lights)
        {
            w.U128(l.EntityId);
            w.U8((byte)l.Kind);
            w.F32(l.Position, 3);
            w.F32(l.Direction, 3);
            w.F32(l.Color, 3);
            w.F32(l.Range);
            w.F32(l.Angle);
        }

        foreach (var p in Poses)
        {
            w.U128(p.EntityId);
            w.U32(p.BoneId);
            w.F32(p.LocalRotation, 4);
            w.F32(p.LocalPosition, 3);
        }

        foreach (var u in Ui)
        {
            w.U128(u.PanelId);
            w.U128(u.TextureHash);
            w.F32(u.Rect, 4);
        }

        foreach (var p in Particles)
        {
            w.U128(p.SystemId);
            w.U128(p.StateHash);
            w.F32(p.Position, 3);
        }
    }

    private void CheckCounts()
    {
        if (Draws.Count > int.MaxValue || Lights.Count > MaxCount || Poses.Count > MaxCount || Ui.Count > MaxCount || Particles.Count > MaxCount)
        {
            throw new InvalidOperationException($"A packet carries at most {MaxCount} lights, poses, panels and particle systems.");
        }
    }

    /// <summary>
    /// Reads a packet. A renderer treats everything it receives as hostile input, so every count is
    /// checked against the bytes present before anything is read.
    /// </summary>
    public static bool TryRead(ReadOnlySpan<byte> source, out RenderPacket packet, out string? error)
    {
        packet = null!;
        error = null;
        if (source.Length < HeaderLength)
        {
            error = $"Packet is {source.Length} bytes, shorter than the {HeaderLength}-byte header.";
            return false;
        }

        var r = new Reader(source);
        var version = r.U16();
        if (version != CurrentVersion)
        {
            error = $"Packet version {version} is not supported; this contract is version {CurrentVersion}.";
            return false;
        }

        var frame = r.U64();
        var tick = r.U64();
        var viewCount = r.U8();
        var flags = (PacketFlags)r.U16();
        var drawCount = r.U32();
        var lightCount = r.U16();
        var poseCount = r.U16();
        var uiCount = r.U16();
        var particleCount = r.U16();

        var needed = HeaderLength
            + (drawCount * (uint)Draw.ByteLength)
            + (lightCount * (uint)Light.ByteLength)
            + (poseCount * (uint)Pose.ByteLength)
            + (uiCount * (uint)UiTexture.ByteLength)
            + (particleCount * (uint)ParticleState.ByteLength);
        if (needed > (uint)source.Length)
        {
            error = $"Header counts {needed} bytes but only {source.Length} arrived.";
            return false;
        }

        var draws = new Draw[drawCount];
        for (var i = 0; i < drawCount; i++)
        {
            draws[i] = new Draw(r.U128(), r.U128(), r.U128(), r.F32(12), (DrawFlags)r.U8());
        }

        var lights = new Light[lightCount];
        for (var i = 0; i < lightCount; i++)
        {
            lights[i] = new Light(r.U128(), (LightKind)r.U8(), r.F32(3), r.F32(3), r.F32(3), r.F32(), r.F32());
        }

        var poses = new Pose[poseCount];
        for (var i = 0; i < poseCount; i++)
        {
            poses[i] = new Pose(r.U128(), r.U32(), r.F32(4), r.F32(3));
        }

        var ui = new UiTexture[uiCount];
        for (var i = 0; i < uiCount; i++)
        {
            ui[i] = new UiTexture(r.U128(), r.U128(), r.F32(4));
        }

        var particles = new ParticleState[particleCount];
        for (var i = 0; i < particleCount; i++)
        {
            particles[i] = new ParticleState(r.U128(), r.U128(), r.F32(3));
        }

        packet = new RenderPacket(version, frame, tick, viewCount, flags, draws, lights, poses, ui, particles);
        return true;
    }

    public override string ToString() =>
        $"packet v{Version} frame {Frame} tick {Tick} views {ViewCount} {Flags}: {Draws.Count} draws, {Lights.Count} lights, {Poses.Count} poses, {Ui.Count} panels, {Particles.Count} particle systems, {ByteLength} bytes";
}

/// <summary>
/// Input events returning from a renderer: device, control, kind, timestamp and a payload whose
/// shape follows the kind. Pose is seven floats (position then rotation); button is one byte;
/// axis is one float; text is UTF-8.
/// </summary>
public sealed record InputEvent(Device Device, ushort Control, InputKind Kind, ulong Timestamp, ReadOnlyMemory<byte> Payload);

public sealed record InputBatch(ulong Frame, IReadOnlyList<InputEvent> Events)
{
    public const int HeaderLength = 8 + 4;

    public const int EventHeaderLength = 1 + 2 + 1 + 8 + 2;

    public const int MaxEventPayload = 65_535;

    public int ByteLength => HeaderLength + Events.Sum(e => EventHeaderLength + e.Payload.Length);

    public byte[] ToArray()
    {
        var bytes = new byte[ByteLength];
        Write(bytes);
        return bytes;
    }

    public void Write(Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, ByteLength);
        var w = new Writer(destination);
        w.U64(Frame);
        w.U32((uint)Events.Count);
        foreach (var e in Events)
        {
            w.U8((byte)e.Device);
            w.U16(e.Control);
            w.U8((byte)e.Kind);
            w.U64(e.Timestamp);
            w.U16((ushort)e.Payload.Length);
            w.Bytes(e.Payload.Span);
        }
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out InputBatch batch, out string? error)
    {
        batch = null!;
        error = null;
        if (source.Length < HeaderLength)
        {
            error = $"Batch is {source.Length} bytes, shorter than the {HeaderLength}-byte header.";
            return false;
        }

        var r = new Reader(source);
        var frame = r.U64();
        var count = r.U32();
        var needed = HeaderLength + (count * (uint)EventHeaderLength);
        if (needed > (uint)source.Length)
        {
            error = $"Header counts {count} events but only {source.Length} bytes arrived.";
            return false;
        }

        var events = new InputEvent[count];
        for (var i = 0; i < count; i++)
        {
            var device = (Device)r.U8();
            var control = r.U16();
            var kind = (InputKind)r.U8();
            var timestamp = r.U64();
            var length = r.U16();
            if (r.Remaining < length)
            {
                error = $"Event {i} wants {length} payload bytes but {r.Remaining} remain.";
                return false;
            }

            events[i] = new InputEvent(device, control, kind, timestamp, r.Bytes(length).ToArray());
        }

        batch = new InputBatch(frame, events);
        return true;
    }

    public override string ToString() => $"input frame {Frame}: {Events.Count} event(s), {ByteLength} bytes";
}

internal ref struct Writer
{
    private readonly Span<byte> _span;

    private int _position;

    public Writer(Span<byte> span)
    {
        _span = span;
        _position = 0;
    }

    public readonly int Position => _position;


    public void U8(byte value) => _span[_position++] = value;

    public void U16(ushort value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(_span[_position..], value);
        _position += 2;
    }

    public void U32(uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(_span[_position..], value);
        _position += 4;
    }

    public void U64(ulong value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(_span[_position..], value);
        _position += 8;
    }

    public void U128(UInt128 value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(_span[_position..], (ulong)value);
        BinaryPrimitives.WriteUInt64LittleEndian(_span[(_position + 8)..], (ulong)(value >> 64));
        _position += 16;
    }

    public void F32(float value)
    {
        BinaryPrimitives.WriteSingleLittleEndian(_span[_position..], value);
        _position += 4;
    }

    public void F32(float[] values, int count)
    {
        if (values.Length != count)
        {
            throw new ArgumentException($"Expected {count} floats, got {values.Length}.", nameof(values));
        }

        foreach (var value in values)
        {
            F32(value);
        }
    }

    public void Bytes(ReadOnlySpan<byte> bytes)
    {
        bytes.CopyTo(_span[_position..]);
        _position += bytes.Length;
    }
}

internal ref struct Reader
{
    private readonly ReadOnlySpan<byte> _span;

    private int _position;

    public Reader(ReadOnlySpan<byte> span)
    {
        _span = span;
        _position = 0;
    }

    public readonly int Remaining => _span.Length - _position;


    public byte U8() => _span[_position++];

    public ushort U16()
    {
        var value = BinaryPrimitives.ReadUInt16LittleEndian(_span[_position..]);
        _position += 2;
        return value;
    }

    public uint U32()
    {
        var value = BinaryPrimitives.ReadUInt32LittleEndian(_span[_position..]);
        _position += 4;
        return value;
    }

    public ulong U64()
    {
        var value = BinaryPrimitives.ReadUInt64LittleEndian(_span[_position..]);
        _position += 8;
        return value;
    }

    public UInt128 U128()
    {
        var low = BinaryPrimitives.ReadUInt64LittleEndian(_span[_position..]);
        var high = BinaryPrimitives.ReadUInt64LittleEndian(_span[(_position + 8)..]);
        _position += 16;
        return new UInt128(high, low);
    }

    public float F32()
    {
        var value = BinaryPrimitives.ReadSingleLittleEndian(_span[_position..]);
        _position += 4;
        return value;
    }

    public float[] F32(int count)
    {
        var values = new float[count];
        for (var i = 0; i < count; i++)
        {
            values[i] = F32();
        }

        return values;
    }

    public ReadOnlySpan<byte> Bytes(int count)
    {
        var bytes = _span.Slice(_position, count);
        _position += count;
        return bytes;
    }
}
