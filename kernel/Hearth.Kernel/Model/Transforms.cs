using System.Numerics;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>A point or direction in space. Doubles inside the kernel; the presentation contract narrows to floats.</summary>
public readonly record struct Vec3(double X, double Y, double Z)
{
    public static readonly Vec3 Zero = new(0, 0, 0);

    public static readonly Vec3 One = new(1, 1, 1);

    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Vec3 operator *(Vec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    public static Vec3 operator *(double s, Vec3 a) => a * s;

    public static Vec3 From(VectorValue v) => new(v.X, v.Y, v.Z);

    public double Dot(Vec3 o) => X * o.X + Y * o.Y + Z * o.Z;

    public Vec3 Cross(Vec3 o) => new(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);

    public double Length => Math.Sqrt(Dot(this));

    public VectorValue ToValue() => new(X, Y, Z);
}

/// <summary>A rotation as x, y, z, w. Normalised on the way in from the wire, trusted as given here.</summary>
public readonly record struct Quat(double X, double Y, double Z, double W)
{
    public static readonly Quat Identity = new(0, 0, 0, 1);

    public static Quat From(QuaternionValue q) => new(q.X, q.Y, q.Z, q.W);

    public Quat Multiply(Quat o) => new(
        W * o.X + X * o.W + Y * o.Z - Z * o.Y,
        W * o.Y - X * o.Z + Y * o.W + Z * o.X,
        W * o.Z + X * o.Y - Y * o.X + Z * o.W,
        W * o.W - X * o.X - Y * o.Y - Z * o.Z);

    public Vec3 Rotate(Vec3 v)
    {
        var q = new Vec3(X, Y, Z);
        var t = 2 * q.Cross(v);
        return v + (W * t) + q.Cross(t);
    }
}

/// <summary>
/// An affine transform in the row-vector convention, which is the one the presentation contract
/// specifies: the three rows are the scaled basis vectors and the fourth is the translation, and a
/// point maps as p' = p.B + t. Twelve doubles, written to the wire as twelve floats.
/// </summary>
public readonly record struct Affine(Vec3 X, Vec3 Y, Vec3 Z, Vec3 T)
{
    public static readonly Affine Identity = new(new(1, 0, 0), new(0, 1, 0), new(0, 0, 1), Vec3.Zero);

    public static Affine FromLocal(VectorValue? position, QuaternionValue? rotation, VectorValue? scale)
    {
        var r = Quat.From(rotation ?? QuaternionValue.Identity);
        var s = Vec3.From(scale ?? EntitySchema.DefaultScale);
        return new Affine(r.Rotate(new Vec3(s.X, 0, 0)), r.Rotate(new Vec3(0, s.Y, 0)), r.Rotate(new Vec3(0, 0, s.Z)), Vec3.From(position ?? EntitySchema.DefaultPosition));
    }

    /// <summary>Maps a point: p' = p.B + t.</summary>
    public Vec3 Apply(Vec3 p) => (p.X * X) + (p.Y * Y) + (p.Z * Z) + T;

    /// <summary>Maps a direction, which ignores translation.</summary>
    public Vec3 ApplyDirection(Vec3 v) => (v.X * X) + (v.Y * Y) + (v.Z * Z);

    /// <summary>Places a local transform under this one: the local maps first, then this.</summary>
    public Affine Compose(Affine local) => new(ApplyDirection(local.X), ApplyDirection(local.Y), ApplyDirection(local.Z), Apply(local.T));

    public Vec3 TransformPoint(Vec3 local) => Apply(local);

    /// <summary>The twelve floats in contract order: X row, Y row, Z row, T row.</summary>
    public float[] ToFloats() =>
    [
        (float)X.X, (float)X.Y, (float)X.Z,
        (float)Y.X, (float)Y.Y, (float)Y.Z,
        (float)Z.X, (float)Z.Y, (float)Z.Z,
        (float)T.X, (float)T.Y, (float)T.Z,
    ];

    public Vec3 Scale => new(X.Length, Y.Length, Z.Length);
}
