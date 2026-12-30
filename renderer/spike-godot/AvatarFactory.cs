using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Builds the spike's avatar: one skinned mesh in the rig's rest pose, shared by every avatar in
/// the crowd, and the skin that binds it to a Skeleton3D. Each bone becomes a tube along its
/// length whose rings reach past both joints, so a bending limb stays covered, and a bone that ends
/// a limb closes with a dome. The rings over the parent joint take half their weight from the
/// parent, so joints fold instead of gap. One number sets the detail: the segments around a tube.
/// </summary>
public static class AvatarFactory
{
    /// <summary>The segments around a trunk or limb bone at default detail.</summary>
    public const int DefaultSegments = 28;

    public sealed record Avatar(Mesh Mesh, Skin Skin, int Vertices, int Triangles, Mesh.ArrayFormat Format);

    /// <summary>Where each bone sits relative to the skeleton when nothing is animated.</summary>
    public static Transform3D[] RestPose()
    {
        var rest = new Transform3D[Rig.Bones.Length];
        for (var b = 0; b < rest.Length; b++)
        {
            var bone = Rig.Bones[b];
            var local = new Transform3D(Basis.Identity, bone.Offset);
            rest[b] = bone.Parent < 0 ? local : rest[bone.Parent] * local;
        }

        return rest;
    }

    public static Avatar Build(int segments)
    {
        if (segments < 6)
        {
            throw new ArgumentOutOfRangeException(nameof(segments), "A tube needs at least six segments to be a tube");
        }

        var rest = RestPose();

        // The thinnest bone each bone leads into, which sets how far its tube runs past the joint.
        var childRadius = new float[Rig.Bones.Length];
        Array.Fill(childRadius, float.MaxValue);
        foreach (var bone in Rig.Bones)
        {
            if (bone.Parent >= 0)
            {
                childRadius[bone.Parent] = Math.Min(childRadius[bone.Parent], bone.Radius);
            }
        }

        var geometry = new Geometry(segments, rest, childRadius);
        for (var b = 0; b < Rig.Bones.Length; b++)
        {
            geometry.AddBone(b);
        }

        geometry.CheckWinding();

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, geometry.Arrays());

        // Godot skins a surface only if it carries bones and weights. If the engine dropped them,
        // the avatar would stand in its rest pose forever and nothing later would say so.
        var format = mesh.SurfaceGetFormat(0);
        const Mesh.ArrayFormat skinned = Mesh.ArrayFormat.FormatBones | Mesh.ArrayFormat.FormatWeights;
        if ((format & skinned) != skinned)
        {
            throw new InvalidOperationException($"The avatar mesh was built without bones and weights: surface format is {format}");
        }

        // One bind per bone, in bone order, each the inverse of the bone's rest transform, so a
        // skeleton left at its rest poses draws the mesh exactly where it was built.
        var skin = new Skin();
        for (var b = 0; b < rest.Length; b++)
        {
            skin.AddBind(b, rest[b].AffineInverse());
        }

        return new Avatar(mesh, skin, geometry.VertexCount, geometry.TriangleCount, format);
    }

    /// <summary>Bones whose end is the end of a part of the body, so their tube closes with a dome.</summary>
    private static bool EndsLimb(Rig.Kind kind) => kind is Rig.Kind.Head or Rig.Kind.Eye or Rig.Kind.Jaw or Rig.Kind.Finger or Rig.Kind.Toe;

    /// <summary>How far a bone's round cross-section is squashed along each axis: a torso is wide and shallow, a hand flat, a chin low.</summary>
    private static Vector3 Shape(Rig.Kind kind) => kind switch
    {
        Rig.Kind.Hips or Rig.Kind.Spine or Rig.Kind.Chest or Rig.Kind.UpperChest => new Vector3(1.25f, 1f, 0.72f),
        Rig.Kind.Hand => new Vector3(0.55f, 1f, 1.25f),
        Rig.Kind.Foot or Rig.Kind.Toe => new Vector3(1f, 0.6f, 1f),
        Rig.Kind.Jaw => new Vector3(1.6f, 0.7f, 1f),
        _ => Vector3.One,
    };

    /// <summary>
    /// Two unit vectors that span the plane across <paramref name="direction"/>. The first lies as
    /// close to the body's side as the direction allows, so squash axes follow the body, not the bone.
    /// </summary>
    private static (Vector3 U, Vector3 V) Frame(Vector3 direction)
    {
        var reference = MathF.Abs(direction.X) < 0.9f ? Vector3.Right : Vector3.Up;
        var u = reference.Cross(direction).Normalized();
        return (u, direction.Cross(u).Normalized());
    }

    private sealed class Geometry(int segments, Transform3D[] rest, float[] childRadius)
    {
        private const float JointOverlap = 0.6f;

        private const float BlendShare = 0.5f;

        private readonly List<Vector3> _positions = [];

        private readonly List<Vector3> _normals = [];

        /// <summary>For each vertex, the point it rings around, so the winding check knows which way is out.</summary>
        private readonly List<Vector3> _centres = [];

        private readonly List<int> _bones = [];

        private readonly List<float> _weights = [];

        private readonly List<int> _indices = [];

        public int VertexCount => _positions.Count;

        public int TriangleCount => _indices.Count / 3;

        public void AddBone(int b)
        {
            var bone = Rig.Bones[b];
            var direction = bone.Direction;
            var radius = bone.Radius;
            var origin = rest[b].Origin;
            var hasParent = bone.Parent >= 0;
            var leads = childRadius[b];
            var closes = EndsLimb(bone.Kind) || leads == float.MaxValue;

            // A tube reaches past each joint by the thinner bone's share of it, so a joint follows
            // the limb and a chest does not swallow the neck. It stops where a dome takes over.
            var below = Math.Min(radius, leads);
            var start = origin - direction * (hasParent ? Math.Min(radius, Rig.Bones[bone.Parent].Radius) * JointOverlap : 0f);
            var end = origin + direction * (bone.Length + (closes ? 0f : below * JointOverlap));
            var joint = hasParent ? origin.DistanceTo(start) / start.DistanceTo(end) : 0f;
            var (u, v) = Frame(direction);
            var shape = Shape(bone.Kind);
            var finger = bone.Kind == Rig.Kind.Finger;
            var ringSegments = finger ? Math.Max(6, segments / 3) : segments;
            var rings = finger ? 3 : 2 + segments / 2;

            var first = VertexCount;
            for (var k = 0; k < rings; k++)
            {
                var t = (float)k / (rings - 1);
                var centre = start.Lerp(end, t);
                var ringRadius = radius * (0.88f + 0.12f * MathF.Sin(MathF.PI * t));
                var weights = hasParent && t <= joint + 1e-3f ? (b, bone.Parent) : (b, b);
                Ring(centre, ringRadius, 0f, u, v, shape, direction, weights, origin, ringSegments);
            }

            Connect(first, rings - 1, ringSegments);

            if (closes)
            {
                // A dome of the tube's own end radius and cross-section, from its last ring to a
                // point one radius on, so a squashed bone closes as the squashed shape it is.
                var domeRings = ringSegments >= 20 ? 3 : 2;
                var domeRadius = radius * 0.88f;
                var previous = VertexCount - ringSegments;
                for (var k = 1; k <= domeRings; k++)
                {
                    Ring(end, domeRadius, (float)k / (domeRings + 1) * MathF.PI / 2, u, v, shape, direction, (b, b), end, ringSegments);
                    Connect(previous, 1, ringSegments);
                    previous = VertexCount - ringSegments;
                }

                var apex = Vertex(end + direction * domeRadius, direction, (b, b), end);
                for (var j = 0; j < ringSegments; j++)
                {
                    _indices.Add(previous + j);
                    _indices.Add(apex);
                    _indices.Add(previous + (j + 1) % ringSegments);
                }
            }
        }

        /// <summary>
        /// One ring of <paramref name="ringSegments"/> vertices around <paramref name="centre"/>, on
        /// a sphere of the given radius squashed by <paramref name="shape"/>, where <paramref name="pitch"/>
        /// is the height angle: zero for the tube, rising through a dome.
        /// </summary>
        private void Ring(Vector3 centre, float radius, float pitch, Vector3 u, Vector3 v, Vector3 shape, Vector3 direction, (int A, int B) weights, Vector3 around, int ringSegments)
        {
            for (var j = 0; j < ringSegments; j++)
            {
                var angle = 2f * MathF.PI * j / ringSegments;
                var radial = u * MathF.Cos(angle) + v * MathF.Sin(angle);
                var offset = radial * MathF.Cos(pitch) + direction * MathF.Sin(pitch);
                Vertex(centre + radius * new Vector3(offset.X * shape.X, offset.Y * shape.Y, offset.Z * shape.Z),
                    new Vector3(offset.X / shape.X, offset.Y / shape.Y, offset.Z / shape.Z).Normalized(), weights, around);
            }
        }

        private int Vertex(Vector3 position, Vector3 normal, (int A, int B) weights, Vector3 around)
        {
            var index = _positions.Count;
            _positions.Add(position);
            _normals.Add(normal);
            _centres.Add(around);
            _bones.Add(weights.A);
            _bones.Add(weights.B);
            _bones.Add(0);
            _bones.Add(0);
            _weights.Add(weights.A == weights.B ? 1f : 1f - BlendShare);
            _weights.Add(weights.A == weights.B ? 0f : BlendShare);
            _weights.Add(0f);
            _weights.Add(0f);
            return index;
        }

        /// <summary>Joins each pair of consecutive rings, <paramref name="ringSegments"/> vertices per ring, starting at <paramref name="first"/>.</summary>
        private void Connect(int first, int spans, int ringSegments)
        {
            for (var k = 0; k < spans; k++)
            {
                var ring = first + k * ringSegments;
                var next = ring + ringSegments;
                for (var j = 0; j < ringSegments; j++)
                {
                    var a = ring + j;
                    var b = ring + (j + 1) % ringSegments;
                    var c = next + j;
                    var d = next + (j + 1) % ringSegments;

                    // Godot draws a triangle whose vertices run clockwise seen from its front.
                    _indices.Add(a);
                    _indices.Add(c);
                    _indices.Add(d);
                    _indices.Add(a);
                    _indices.Add(d);
                    _indices.Add(b);
                }
            }
        }

        /// <summary>Throws if any triangle's front faces its own axis. Godot culls back faces, so one would be a hole.</summary>
        public void CheckWinding()
        {
            for (var i = 0; i < _indices.Count; i += 3)
            {
                var p = _indices[i];
                var q = _indices[i + 1];
                var r = _indices[i + 2];
                var a = _positions[p];
                var b = _positions[q];
                var c = _positions[r];
                var front = (c - a).Cross(b - a);
                var outward = (a + b + c) / 3 - (_centres[p] + _centres[q] + _centres[r]) / 3;
                if (front.Dot(outward) <= 0f)
                {
                    var bone = Rig.Bones[_bones[p * 4]];
                    throw new InvalidOperationException($"Avatar triangle {i / 3} on bone {bone.Kind} ({_bones[p * 4]}) faces inward: front={front}, outward={outward}, a={a}, b={b}, c={c}");
                }
            }
        }

        public Godot.Collections.Array Arrays()
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _positions.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Bones] = _bones.ToArray();
            arrays[(int)Mesh.ArrayType.Weights] = _weights.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
            return arrays;
        }
    }
}
