using System;
using System.Collections.Generic;
using Godot;
using Hearth.Kernel.Ids;

/// <summary>
/// The rig the spike animates: the fifty-five bones of a VRM 1.0 humanoid, which is the rig
/// standard the avatar design adopts. Phase 1's avatar system replaces it; the spike needs a
/// representative skeleton, not the final one. Each bone carries its offset from its parent, its
/// kind and its side, so the mesh generator and the animation share one table.
/// </summary>
public static class Rig
{
    /// <summary>Content address of the avatar mesh. Godot maps it to the generated skinned mesh.</summary>
    public static readonly ContentHash MeshHash = ContentHash.Of("hearth/spike/avatar-vrm1-mannequin");

    public static readonly Bone[] Bones = Build();

    public enum Kind
    {
        Hips, Spine, Chest, UpperChest, Neck, Head, Eye, Jaw,
        Shoulder, UpperArm, LowerArm, Hand, Finger,
        UpperLeg, LowerLeg, Foot, Toe,
    }

    /// <param name="Side">+1 for the left side of the body, -1 for the right, 0 for the centre.</param>
    public readonly record struct Bone(int Parent, Vector3 Offset, Vector3 Direction, float Length, float Radius, Kind Kind, int Side);

    private static Bone[] Build()
    {
        var bones = new List<Bone>();
        Vector3 up = new(0, 1, 0), down = new(0, -1, 0), front = new(0, 0, 1);

        int Add(int parent, Vector3 offset, Vector3 direction, float length, float radius, Kind kind, int side = 0)
        {
            bones.Add(new Bone(parent, offset, direction.Normalized(), length, radius, kind, side));
            return bones.Count - 1;
        }

        // Trunk and head: indices 0 to 8, so bones of one kind are not contiguous across the body.
        // A person's proportions: a head a little over a fifth of a metre tall, on a neck that shows.
        var hips = Add(-1, new Vector3(0, 0.98f, 0), up, 0.10f, 0.14f, Kind.Hips);
        var spine = Add(hips, new Vector3(0, 0.10f, 0), up, 0.14f, 0.12f, Kind.Spine);
        var chest = Add(spine, new Vector3(0, 0.14f, 0), up, 0.16f, 0.13f, Kind.Chest);
        var upperChest = Add(chest, new Vector3(0, 0.16f, 0), up, 0.14f, 0.14f, Kind.UpperChest);
        var neck = Add(upperChest, new Vector3(0, 0.14f, 0), up, 0.08f, 0.05f, Kind.Neck);
        var head = Add(neck, new Vector3(0, 0.08f, 0), up, 0.14f, 0.095f, Kind.Head);

        // The eyes sit on the head's surface, not inside it; the jaw is a wide, low chin.
        Add(head, new Vector3(0.032f, 0.10f, 0.082f), front, 0.01f, 0.014f, Kind.Eye, +1);
        Add(head, new Vector3(-0.032f, 0.10f, 0.082f), front, 0.01f, 0.014f, Kind.Eye, -1);
        Add(head, new Vector3(0, 0.025f, 0.05f), front, 0.045f, 0.03f, Kind.Jaw);

        // Arms with the fifteen finger bones each hand carries in VRM, then the legs. Per side.
        // Arms hang at the sides, so a palm faces the thigh: the hand is flat across, wide front
        // to back, its fingers spread front to back and its thumb pointing forward.
        foreach (var side in new[] { +1, -1 })
        {
            var outward = new Vector3(side, 0, 0);
            var shoulder = Add(upperChest, new Vector3(0.06f * side, 0.11f, 0), outward, 0.14f, 0.055f, Kind.Shoulder, side);
            var upperArm = Add(shoulder, new Vector3(0.14f * side, 0, 0), down, 0.28f, 0.048f, Kind.UpperArm, side);
            var lowerArm = Add(upperArm, new Vector3(0, -0.28f, 0), down, 0.26f, 0.04f, Kind.LowerArm, side);
            var hand = Add(lowerArm, new Vector3(0, -0.26f, 0), down, 0.09f, 0.035f, Kind.Hand, side);

            var thumbRoot = Add(hand, new Vector3(0.012f * side, -0.03f, 0.03f), new Vector3(0.15f * side, -0.45f, 0.88f), 0.045f, 0.012f, Kind.Finger, side);
            var thumbMid = Add(thumbRoot, bones[thumbRoot].Direction * bones[thumbRoot].Length, new Vector3(0, -0.7f, 0.7f), 0.03f, 0.011f, Kind.Finger, side);
            Add(thumbMid, bones[thumbMid].Direction * bones[thumbMid].Length, new Vector3(0, -0.8f, 0.6f), 0.025f, 0.010f, Kind.Finger, side);

            var fingers = new (float Z, float L0, float L1, float L2)[]
            {
                (0.027f, 0.040f, 0.025f, 0.020f),
                (0.009f, 0.045f, 0.030f, 0.022f),
                (-0.009f, 0.040f, 0.028f, 0.020f),
                (-0.027f, 0.032f, 0.022f, 0.018f),
            };
            foreach (var f in fingers)
            {
                var proximal = Add(hand, new Vector3(0, -0.085f, f.Z), down, f.L0, 0.009f, Kind.Finger, side);
                var intermediate = Add(proximal, new Vector3(0, -f.L0, 0), down, f.L1, 0.0085f, Kind.Finger, side);
                Add(intermediate, new Vector3(0, -f.L1, 0), down, f.L2, 0.008f, Kind.Finger, side);
            }

            // The ankle sits five centimetres up so the sole rests on the floor, a little behind the shin.
            var upperLeg = Add(hips, new Vector3(0.10f * side, -0.04f, 0), down, 0.42f, 0.08f, Kind.UpperLeg, side);
            var lowerLeg = Add(upperLeg, new Vector3(0, -0.42f, 0), down, 0.42f, 0.055f, Kind.LowerLeg, side);
            var foot = Add(lowerLeg, new Vector3(0, -0.47f, -0.04f), front, 0.14f, 0.05f, Kind.Foot, side);
            Add(foot, new Vector3(0, -0.02f, 0.13f), front, 0.05f, 0.04f, Kind.Toe, side);
        }

        return bones.ToArray();
    }

    /// <summary>A rotation of <paramref name="angle"/> radians about <paramref name="axis"/>.</summary>
    public static Quaternion Swing(Vector3 axis, float angle)
    {
        var s = MathF.Sin(angle / 2);
        return new Quaternion(axis.X * s, axis.Y * s, axis.Z * s, MathF.Cos(angle / 2));
    }
}
