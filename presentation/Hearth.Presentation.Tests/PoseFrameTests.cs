using Hearth.Presentation;

namespace Hearth.Presentation.Tests;

/// <summary>A frame of poses costs no allocation once its buffers are sized, and reads the same bytes the record codec does.</summary>
public class PoseFrameTests
{
    private static BonePose[] Crowd(int avatars, int bones) =>
        (from a in Enumerable.Range(0, avatars) from b in Enumerable.Range(0, bones) select new BonePose(((UInt128)(ulong)(a + 1) << 64) | (UInt128)0xfeed, (uint)b, b * 0.1f, a * 0.01f, 0.5f, 0.7071f, a, b * 0.25f, -a * 0.5f)).ToArray();

    private static Pose[] Records(BonePose[] poses) =>
        poses.Select(static p => new Pose(p.EntityId, p.BoneId, [p.Rotation.X, p.Rotation.Y, p.Rotation.Z, p.Rotation.W], [p.Position.X, p.Position.Y, p.Position.Z])).ToArray();

    [Fact]
    public void A_pose_frame_is_a_packet_the_record_codec_reads_with_no_draws()
    {
        var poses = Crowd(3, 16);
        var bytes = new byte[PoseFrame.ByteLength(poses.Length)];
        PoseFrame.Write(77, 76, poses, bytes);

        Assert.True(PoseFrame.IsPosesOnly(bytes));
        Assert.True(RenderPacket.TryRead(bytes, out var packet, out var error), error);
        Assert.Equal(PacketFlags.PosesOnly, packet.Flags);
        Assert.Equal(77ul, packet.Frame);
        Assert.Empty(packet.Draws);
        Assert.Equal(poses.Length, packet.Poses.Count);
        Assert.Equal(bytes, packet.ToArray());

        var held = new BonePose[poses.Length];
        Assert.True(PoseFrame.TryRead(bytes, held, out var count, out var frame, out var tick, out error), error);
        Assert.Equal(poses.Length, count);
        Assert.Equal(77ul, frame);
        Assert.Equal(76ul, tick);
        Assert.Equal(poses, held);
    }

    [Fact]
    public void The_struct_codec_reads_the_poses_of_a_full_packet_after_its_draws_and_lights()
    {
        var poses = Crowd(2, 4);
        var packet = new RenderPacket(RenderPacket.CurrentVersion, 9, 8, 1, PacketFlags.None,
            [new Draw(5, 6, 7, new float[12], DrawFlags.None), new Draw(8, 9, 10, new float[12], DrawFlags.Transparent)],
            [new Light(11, LightKind.Point, [1, 2, 3], [0, 0, 0], [1, 1, 1], 5, 1)],
            Records(poses), [], []);
        var bytes = packet.ToArray();

        Assert.False(PoseFrame.IsPosesOnly(bytes));
        var held = new BonePose[poses.Length];
        Assert.True(PoseFrame.TryRead(bytes, held, out var count, out var frame, out var tick, out var error), error);
        Assert.Equal(poses.Length, count);
        Assert.Equal(9ul, frame);
        Assert.Equal(8ul, tick);
        Assert.Equal(poses, held);
    }

    [Fact]
    public void A_pose_costs_no_allocation_once_the_buffers_are_sized()
    {
        var poses = Crowd(50, 16);
        var bytes = new byte[PoseFrame.ByteLength(poses.Length)];
        var held = new BonePose[poses.Length];
        PoseFrame.Write(1, 1, poses, bytes);
        PoseFrame.TryRead(bytes, held, out _, out _, out _, out _);

        // The warm-up outlasts the JIT's first tiers; the measured loop holds no assertion, as the assertion itself allocates.
        // The first window after warm-up still holds the runtime's own one-time bookkeeping, so the second is the one measured.
        for (var frame = 2ul; frame < 2_000; frame++)
        {
            PoseFrame.Write(frame, frame, poses, bytes);
            PoseFrame.TryRead(bytes, held, out _, out _, out _, out _);
        }

        long spent;
        int read;
        var allRead = Measure(out spent, out read);
        allRead &= Measure(out spent, out read);

        Assert.True(allRead);
        Assert.Equal(poses.Length * 198, read);
        Assert.Equal(0, spent);
        return;

        bool Measure(out long allocated, out int read)
        {
            read = 0;
            var allRead = true;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 2ul; frame < 200; frame++)
            {
                PoseFrame.Write(frame, frame, poses, bytes);
                allRead &= PoseFrame.IsPosesOnly(bytes);
                allRead &= PoseFrame.TryRead(bytes, held, out var count, out _, out _, out _);
                read += count;
            }

            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            return allRead;
        }
    }

    [Fact]
    public void A_pose_frame_treats_every_packet_as_hostile_input()
    {
        var poses = Crowd(1, 2);
        var bytes = new byte[PoseFrame.ByteLength(poses.Length)];
        PoseFrame.Write(1, 1, poses, bytes);

        var held = new BonePose[poses.Length];
        Assert.False(PoseFrame.TryRead(bytes.AsSpan(0, PoseFrame.HeaderLength + 10), held, out _, out _, out _, out var error));
        Assert.Contains("arrived", error, StringComparison.Ordinal);

        var small = new BonePose[1];
        Assert.False(PoseFrame.TryRead(bytes, small, out _, out _, out _, out error));
        Assert.Contains("holds 1", error, StringComparison.Ordinal);

        bytes[0] = 2;
        Assert.False(PoseFrame.TryRead(bytes, held, out _, out _, out _, out error));
        Assert.Contains("version 2", error, StringComparison.Ordinal);
        Assert.False(PoseFrame.IsPosesOnly(bytes));
    }

    [Fact]
    public void A_pose_frame_refuses_more_poses_than_a_packet_carries()
    {
        var poses = new BonePose[RenderPacket.MaxCount + 1];
        Assert.Throws<InvalidOperationException>(() => PoseFrame.Write(1, 1, poses, new byte[PoseFrame.ByteLength(poses.Length)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => PoseFrame.Write(1, 1, poses.AsSpan(0, 4), new byte[10]));
    }
}
