using System.Buffers.Binary;
using System.Numerics;

namespace Hearth.Presentation;

/// <summary>
/// One bone's pose as a value with no object of its own: the body's id, the bone's index, its local
/// rotation and its local position, forty-eight bytes on the wire and the same in memory. A renderer
/// reads a frame of these into a buffer it keeps, so a pose stream allocates nothing per frame.
/// </summary>
public readonly struct BonePose(UInt128 entityId, uint boneId, float rotationX, float rotationY, float rotationZ, float rotationW, float positionX, float positionY, float positionZ)
{
    public const int ByteLength = 16 + 4 + 16 + 12;

    public UInt128 EntityId { get; } = entityId;

    public uint BoneId { get; } = boneId;

    /// <summary>The local rotation as x, y, z, w.</summary>
    public Vector4 Rotation { get; } = new(rotationX, rotationY, rotationZ, rotationW);

    /// <summary>The local position.</summary>
    public Vector3 Position { get; } = new(positionX, positionY, positionZ);

    /// <summary>Writes the pose as the contract's packet carries it.</summary>
    public void Write(Span<byte> destination)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(destination, (ulong)EntityId);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[8..], (ulong)(EntityId >> 64));
        BinaryPrimitives.WriteUInt32LittleEndian(destination[16..], BoneId);
        WriteRotation(destination[20..]);
        BinaryPrimitives.WriteSingleLittleEndian(destination[36..], Position.X);
        BinaryPrimitives.WriteSingleLittleEndian(destination[40..], Position.Y);
        BinaryPrimitives.WriteSingleLittleEndian(destination[44..], Position.Z);
    }

    /// <summary>Reads one pose from a packet's pose section.</summary>
    public static BonePose Read(ReadOnlySpan<byte> source) =>
        new(
            new UInt128(BinaryPrimitives.ReadUInt64LittleEndian(source[8..]), BinaryPrimitives.ReadUInt64LittleEndian(source)),
            BinaryPrimitives.ReadUInt32LittleEndian(source[16..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[20..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[24..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[28..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[32..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[36..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[40..]),
            BinaryPrimitives.ReadSingleLittleEndian(source[44..]));

    private readonly void WriteRotation(Span<byte> destination)
    {
        BinaryPrimitives.WriteSingleLittleEndian(destination, Rotation.X);
        BinaryPrimitives.WriteSingleLittleEndian(destination[4..], Rotation.Y);
        BinaryPrimitives.WriteSingleLittleEndian(destination[8..], Rotation.Z);
        BinaryPrimitives.WriteSingleLittleEndian(destination[12..], Rotation.W);
    }

    public override string ToString() => $"{EntityId} bone {BoneId}";
}

/// <summary>
/// A frame of poses as a packet the contract's codec reads: the same version 1 header with the
/// <see cref="PacketFlags.PosesOnly"/> flag and only the pose list filled. Both directions write into
/// buffers the caller keeps, so a frame of poses costs no allocation once the buffers are sized.
/// <see cref="RenderPacket.TryRead"/> reads one of these as a packet with no draws; this reads it
/// without making an object per pose.
/// </summary>
public static class PoseFrame
{
    /// <summary>Where the header ends and the lists begin.</summary>
    public const int HeaderLength = RenderPacket.HeaderLength;

    /// <summary>The bytes of a poses-only frame of <paramref name="count"/> poses.</summary>
    public static int ByteLength(int count) => HeaderLength + (count * BonePose.ByteLength);

    /// <summary>True when the packet is version 1 and carries the poses-only flag; false for anything shorter than a header or another version.</summary>
    public static bool IsPosesOnly(ReadOnlySpan<byte> source) =>
        source.Length >= HeaderLength
        && BinaryPrimitives.ReadUInt16LittleEndian(source) == RenderPacket.CurrentVersion
        && ((PacketFlags)BinaryPrimitives.ReadUInt16LittleEndian(source[19..]) & PacketFlags.PosesOnly) != 0;

    /// <summary>Writes a poses-only frame: the header, then each pose in order.</summary>
    public static void Write(ulong frame, ulong tick, ReadOnlySpan<BonePose> poses, Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, ByteLength(poses.Length));
        if (poses.Length > RenderPacket.MaxCount)
        {
            throw new InvalidOperationException($"A frame carries at most {RenderPacket.MaxCount} poses.");
        }

        BinaryPrimitives.WriteUInt16LittleEndian(destination, RenderPacket.CurrentVersion);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[2..], frame);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[10..], tick);
        destination[18] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(destination[19..], (ushort)PacketFlags.PosesOnly);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[21..], 0);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[25..], 0);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[27..], (ushort)poses.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[29..], 0);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[31..], 0);

        var at = HeaderLength;
        foreach (ref readonly var pose in poses)
        {
            pose.Write(destination[at..]);
            at += BonePose.ByteLength;
        }
    }

    /// <summary>
    /// Reads the poses of any version 1 packet into <paramref name="destination"/>, skipping its other
    /// lists, and gives their count. A renderer treats everything it receives as hostile input, so the
    /// counts are checked against the bytes present and against the destination before anything is read.
    /// </summary>
    public static bool TryRead(ReadOnlySpan<byte> source, Span<BonePose> destination, out int count, out ulong frame, out ulong tick, out string? error)
    {
        count = 0;
        frame = 0;
        tick = 0;
        error = null;
        if (source.Length < HeaderLength)
        {
            error = $"Packet is {source.Length} bytes, shorter than the {HeaderLength}-byte header.";
            return false;
        }

        var version = BinaryPrimitives.ReadUInt16LittleEndian(source);
        if (version != RenderPacket.CurrentVersion)
        {
            error = $"Packet version {version} is not supported; this contract is version {RenderPacket.CurrentVersion}.";
            return false;
        }

        frame = BinaryPrimitives.ReadUInt64LittleEndian(source[2..]);
        tick = BinaryPrimitives.ReadUInt64LittleEndian(source[10..]);
        var drawCount = BinaryPrimitives.ReadUInt32LittleEndian(source[21..]);
        var lightCount = BinaryPrimitives.ReadUInt16LittleEndian(source[25..]);
        var poseCount = BinaryPrimitives.ReadUInt16LittleEndian(source[27..]);
        var uiCount = BinaryPrimitives.ReadUInt16LittleEndian(source[29..]);
        var particleCount = BinaryPrimitives.ReadUInt16LittleEndian(source[31..]);

        var needed = HeaderLength
            + (drawCount * (uint)Draw.ByteLength)
            + (lightCount * (uint)Light.ByteLength)
            + ((uint)poseCount * BonePose.ByteLength)
            + ((uint)uiCount * UiTexture.ByteLength)
            + ((uint)particleCount * ParticleState.ByteLength);
        if (needed > (uint)source.Length)
        {
            error = $"Header counts {needed} bytes but only {source.Length} arrived.";
            return false;
        }

        if (poseCount > destination.Length)
        {
            error = $"Packet carries {poseCount} poses and the reader holds {destination.Length}.";
            return false;
        }

        var at = HeaderLength + (int)(drawCount * (uint)Draw.ByteLength) + (int)(lightCount * (uint)Light.ByteLength);
        for (var i = 0; i < poseCount; i++)
        {
            destination[i] = BonePose.Read(source[at..]);
            at += BonePose.ByteLength;
        }

        count = poseCount;
        return true;
    }
}
