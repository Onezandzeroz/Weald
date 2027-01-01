using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Presentation;

/// <summary>
/// The kernel side of the spike, inside the Godot process. It holds a real world: the corpus
/// room, plus one entity per avatar carrying a mesh component. Every frame the kernel's packet
/// builder draws the world, this feed adds the avatars' bones on the contract's pose record, and
/// the whole packet is encoded with the real codec. The renderer gets bytes, exactly as it would
/// across a process boundary, so the codec's cost is in the measurement.
/// </summary>
public sealed class StressFeed
{
    /// <summary>The corpus room's floor and table. The feed widens the floor so the whole crowd stands on it, and moves the table, with its lamp, out of the viewer's way.</summary>
    private static readonly ElementId FloorId = ElementId.Parse("018bcfe5680000000000000000000003");

    private static readonly ElementId TableId = ElementId.Parse("018bcfe5680000000000000000000004");

    private const int MeshField = 1;

    private const int Columns = 10;

    private readonly World _world;

    /// <summary>The resident the setup is committed as, who stays in the world as its maker.</summary>
    private readonly ResidentId _maker;

    private readonly ElementId[] _avatars;

    private readonly UInt128[] _avatarIds;

    private readonly int _extraDraws;

    private ulong _frame;

    private float _time;

    private byte[] _buffer = [];

    private BonePose[]? _poses;

    public StressFeed(string repoRoot, int avatars, int extraDraws)
    {
        _extraDraws = extraDraws;
        var parsed = WorldJson.Parse(File.ReadAllText(Path.Combine(repoRoot, "corpus", "worlds", "first-light", "world.body.json")));
        if (parsed.IsError)
        {
            throw new InvalidOperationException(parsed.Error!.ToString());
        }

        _world = parsed.Value;
        var maker = Resident.Human("Mira", Role.Maker);
        var joined = _world.Join(maker);
        if (joined.IsError)
        {
            throw new InvalidOperationException(joined.Error!.ToString());
        }

        _maker = maker.Id;
        var room = _world.GetEntity(ElementId.Parse("018bcfe5680000000000000000000002"))!;
        var avatarMesh = new Dictionary<int, Value> { [MeshField] = new AssetValue(Rig.MeshHash, "hmesh") };
        var boxMesh = new Dictionary<int, Value> { [MeshField] = new AssetValue(ContentHash.Of("hearth/spike/box"), "hmesh") };

        // Fixed ids, so the world and every packet built from it are the same on every run. The
        // kernel plans a whole change set before it executes any of it, so the entities land in one
        // commit and their mesh components in the next.
        var setup = new List<Change>
        {
            // A metre apart, five rows deep, all facing the viewer at the origin: the pose a headset has.
            // The table stands beside the viewer, to their right, where it lights them without blocking anyone.
            new SetField(FloorId, EntitySchema.PositionField, new VectorValue(0, -0.05f, -4)),
            new SetField(FloorId, EntitySchema.ScaleField, new VectorValue(28, 0.1f, 20)),
            new SetField(TableId, EntitySchema.PositionField, new VectorValue(3.2f, 0.75f, -0.9f)),
        };
        var dress = new List<Change>();
        _avatars = new ElementId[avatars];
        for (var i = 0; i < avatars; i++)
        {
            var id = ElementId.FromTimestamp(1_700_000_000_000, (ulong)(0x2000 + i));
            var x = (i % Columns - (Columns - 1) / 2f) * 1.1f;
            var z = -2.5f - i / Columns * 1.3f;
            _avatars[i] = id;
            setup.Add(new AddEntity(room.Id, new Dictionary<int, Value>
            {
                [EntitySchema.PositionField] = new VectorValue(x, 0, z),
                [EntitySchema.RotationField] = new QuaternionValue(0, 0, 0, 1),
            }) { Id = id, Name = $"Avatar {i}" });
            dress.Add(new AddComponent(id, "core.mesh", 1, avatarMesh));
        }

        // Extra instanced boxes behind the crowd, for pushing the scene beyond the crowd's one mesh.
        for (var i = 0; i < extraDraws; i++)
        {
            var id = ElementId.FromTimestamp(1_700_000_000_000, (ulong)(0x1000 + i));
            setup.Add(new AddEntity(room.Id, new Dictionary<int, Value>
            {
                [EntitySchema.PositionField] = new VectorValue((i % 40 - 20) * 0.7f, 0.25f, -9f - i / 40 * 0.7f),
                [EntitySchema.ScaleField] = new VectorValue(0.5f, 0.5f, 0.5f),
            }) { Id = id, Name = $"Box {i}" });
            dress.Add(new AddComponent(id, "core.mesh", 1, boxMesh));
        }

        Commit(setup);
        Commit(dress);
        _avatarIds = _avatars.Select(PacketBuilder.ToUInt128).ToArray();
    }

    private void Commit(List<Change> changes)
    {
        var committed = _world.Commit(ChangeSet.Of(changes), _maker, LayerId.Session);
        if (committed.IsError)
        {
            throw new InvalidOperationException(committed.Error!.ToString());
        }
    }

    public int AvatarCount => _avatars.Length;

    /// <summary>How long the crowd has been walking, in the feed's own clock. Compared with wall-clock time it shows whether the motion ran at real speed.</summary>
    public float Time => _time;

    public int ExtraDraws => _extraDraws;

    /// <summary>Ids of the avatar entities as they appear on the wire, for the renderer to key its nodes by.</summary>
    public IReadOnlyList<UInt128> AvatarIds => _avatarIds;

    /// <summary>Encodes a packet with the contract codec, into a buffer reused from frame to frame.</summary>
    public ReadOnlySpan<byte> Encode(RenderPacket packet)
    {
        if (_buffer.Length < packet.ByteLength)
        {
            _buffer = new byte[packet.ByteLength];
        }

        packet.Write(_buffer);
        return _buffer.AsSpan(0, packet.ByteLength);
    }

    /// <summary>Builds the next packet: the kernel's draws and lights, plus every avatar's bones.</summary>
    public RenderPacket Next(double delta)
    {
        _time += (float)delta;
        _frame++;
        _world.Tick++;
        var built = PacketBuilder.Build(_world, _frame, fullReload: _frame == 1);
        var poses = new List<Pose>(_avatars.Length * Rig.Bones.Length);
        for (var a = 0; a < _avatars.Length; a++)
        {
            // Each avatar walks on its own phase, spread by the golden angle, so the crowd is not a chorus line.
            var cycle = _time * MathF.PI * 2 * 1.3f + a * 0.618034f * MathF.PI * 2;
            var swing = MathF.Sin(cycle);
            for (var b = 0; b < Rig.Bones.Length; b++)
            {
                var (position, rotation) = PoseFor(Rig.Bones[b], cycle, swing);
                poses.Add(new Pose(_avatarIds[a], (uint)b, [rotation.X, rotation.Y, rotation.Z, rotation.W], [position.X, position.Y, position.Z]));
            }
        }

        return built with { Poses = poses };
    }

    /// <summary>
    /// The next frame's poses in a buffer kept from frame to frame, so a frame costs no object per
    /// bone. Nothing else moves after the first packet: the draw list and the lights stand.
    /// </summary>
    public ReadOnlySpan<BonePose> NextPoses(double delta)
    {
        _time += (float)delta;
        _frame++;
        _world.Tick++;
        _poses ??= new BonePose[_avatars.Length * Rig.Bones.Length];
        var at = 0;
        for (var a = 0; a < _avatars.Length; a++)
        {
            var cycle = _time * MathF.PI * 2 * 1.3f + a * 0.618034f * MathF.PI * 2;
            var swing = MathF.Sin(cycle);
            for (var b = 0; b < Rig.Bones.Length; b++)
            {
                var (position, rotation) = PoseFor(Rig.Bones[b], cycle, swing);
                _poses[at++] = new BonePose(_avatarIds[a], (uint)b, rotation.X, rotation.Y, rotation.Z, rotation.W, position.X, position.Y, position.Z);
            }
        }

        return _poses.AsSpan(0, at);
    }

    /// <summary>Encodes a poses-only frame with the contract's codec, into the buffer reused from frame to frame.</summary>
    public ReadOnlySpan<byte> EncodePoses(ReadOnlySpan<BonePose> poses)
    {
        var length = PoseFrame.ByteLength(poses.Length);
        if (_buffer.Length < length)
        {
            _buffer = new byte[length];
        }

        PoseFrame.Write(_frame, _world.Tick, poses, _buffer);
        return _buffer.AsSpan(0, length);
    }

    /// <summary>
    /// A walk cycle on the rig's rest pose. Legs swing from the hip and bend only at the back of the
    /// stride, arms swing against the leg on their own side, elbows only forwards, and the trunk
    /// bobs and turns a little. Nothing here is retargeting; it only has to move every bone every frame.
    /// </summary>
    private static (Vector3 Position, Quaternion Rotation) PoseFor(Rig.Bone bone, float cycle, float swing)
    {
        var own = swing * bone.Side;
        switch (bone.Kind)
        {
            case Rig.Kind.Hips:
                return (bone.Offset + Vector3.Up * MathF.Abs(swing) * 0.03f, Rig.Swing(Vector3.Up, swing * 0.08f));
            case Rig.Kind.Spine:
                return (bone.Offset, Rig.Swing(Vector3.Right, 0.05f + MathF.Sin(cycle * 2) * 0.02f));
            case Rig.Kind.Chest:
                return (bone.Offset, Rig.Swing(Vector3.Up, swing * 0.12f));
            case Rig.Kind.UpperChest:
                return (bone.Offset, Rig.Swing(Vector3.Right, 0.02f));
            case Rig.Kind.Neck:
                return (bone.Offset, Rig.Swing(Vector3.Right, 0.03f));
            case Rig.Kind.Head:
                return (bone.Offset, Rig.Swing(Vector3.Up, MathF.Sin(cycle * 0.6f) * 0.2f) * Rig.Swing(Vector3.Right, 0.04f));
            case Rig.Kind.Shoulder:
                return (bone.Offset, Rig.Swing(Vector3.Back, own * 0.05f));
            case Rig.Kind.UpperArm:
                return (bone.Offset, Rig.Swing(Vector3.Right, own * 0.5f));
            case Rig.Kind.LowerArm:
                return (bone.Offset, Rig.Swing(Vector3.Right, -0.25f - MathF.Max(0, own) * 0.5f));
            case Rig.Kind.Finger:
                return (bone.Offset, Rig.Swing(Vector3.Right, -0.35f));
            case Rig.Kind.UpperLeg:
                return (bone.Offset, Rig.Swing(Vector3.Right, -own * 0.55f));
            case Rig.Kind.LowerLeg:
                return (bone.Offset, Rig.Swing(Vector3.Right, MathF.Max(0, own) * 0.9f));
            case Rig.Kind.Foot:
                return (bone.Offset, Rig.Swing(Vector3.Right, -own * 0.15f));
            default:
                return (bone.Offset, Quaternion.Identity);
        }
    }
}
