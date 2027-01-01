using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Presentation;

namespace Hearth.Kernel.Presentation;

/// <summary>What a mesh costs to draw, as the importer records it: its triangles, and its bones when it is skinned.</summary>
public sealed record MeshFact(long Triangles, int Bones);

/// <summary>
/// What a frame costs, as the first renderer spike measured it on one machine: a 2020 laptop with a
/// mobile graphics card, on 2026-12-31, at the reference setting. Every constant names where it came
/// from; a reference PC re-measures them, and the model is replaced, not tuned.
/// </summary>
public sealed record FrameCostModel(double FixedMs, double ReferencePixels, double TrianglePassNs, double DrawUs, double PoseUs)
{
    /// <summary>
    /// The spike's numbers. The empty room cost 2.4 to 2.6 ms of GPU at 9 million pixels with MSAA 4x,
    /// which is the fixed cost of presenting a frame, and it scales with the pixels. A frame of 50
    /// avatars submitted 6.15 million primitives, triangles in every pass, in 5.6 ms, so one costs
    /// about 0.5 ns once the room is taken out. Building a packet cost 1.5 us a draw on the kernel's
    /// side, and decoding and applying 2,750 poses 0.3 ms on the renderer's.
    /// </summary>
    public static FrameCostModel Spike { get; } = new(FixedMs: 2.5, ReferencePixels: 4032d * 2240d, TrianglePassNs: 0.5, DrawUs: 1.5, PoseUs: 0.11);

    /// <summary>The frame of a refresh rate, in milliseconds.</summary>
    public static double FrameMs(double hertz) => 1000 / hertz;
}

/// <summary>Within the ceiling with room for the model's error, at the ceiling, over it, or priced only in part.</summary>
public enum FrameVerdict { Within, AtTheCeiling, Over, Unpriced }

/// <summary>A scene's frame as the model prices it, with the ledger that sums to it.</summary>
public sealed record FrameCost(double FrameMs, double SpareFraction, double FixedMs, double TriangleMs, double DrawMs, double PoseMs, long TrianglePasses, IReadOnlyList<UInt128> Unpriced)
{
    /// <summary>The rule's margin: a full room leaves this fraction of the frame to spare.</summary>
    public const double DefaultSpare = 0.25;

    public double TotalMs => FixedMs + TriangleMs + DrawMs + PoseMs;

    /// <summary>What the scene may spend: the frame less its spare.</summary>
    public double CeilingMs => FrameMs * (1 - SpareFraction);

    /// <summary>The share of the ceiling the scene spends.</summary>
    public double Share => TotalMs / CeilingMs;

    public FrameVerdict Verdict => Unpriced.Count > 0 ? FrameVerdict.Unpriced : Share <= 0.8 ? FrameVerdict.Within : Share <= 1 ? FrameVerdict.AtTheCeiling : FrameVerdict.Over;
}

/// <summary>
/// The frame budget rule: a scene's frame, priced from what the render packet carries, must leave a
/// quarter of the frame to spare. The first rule prices what the spike measured and nothing it did
/// not; a mesh whose cost is not known is named, never guessed, and the verdict says so.
/// </summary>
public static class FrameBudget
{
    /// <summary>
    /// Prices a packet. <paramref name="meshes"/> gives each mesh's cost by its address, as the
    /// importer records it. <paramref name="pixels"/> is what a frame paints, both eyes on a headset.
    /// <paramref name="passes"/> is how many times a shadow-casting draw is drawn: the main pass and
    /// the shadow pass, per eye. A draw that casts no shadow is drawn once.
    /// </summary>
    public static FrameCost Price(RenderPacket packet, IReadOnlyDictionary<UInt128, MeshFact> meshes, long pixels, int passes, double hertz, FrameCostModel? model = null, double spare = FrameCost.DefaultSpare)
    {
        var m = model ?? FrameCostModel.Spike;
        var trianglePasses = 0L;
        var unpriced = new List<UInt128>();
        foreach (var draw in packet.Draws)
        {
            if (!meshes.TryGetValue(draw.MeshHash, out var fact))
            {
                unpriced.Add(draw.MeshHash);
                continue;
            }

            var drawPasses = (draw.Flags & DrawFlags.CastsShadow) != 0 ? Math.Max(1, passes) : 1;
            trianglePasses += fact.Triangles * drawPasses;
        }

        var fixedMs = m.FixedMs * pixels / m.ReferencePixels;
        return new FrameCost(
            FrameCostModel.FrameMs(hertz),
            spare,
            fixedMs,
            trianglePasses * m.TrianglePassNs / 1_000_000,
            packet.Draws.Count * m.DrawUs / 1_000,
            packet.Poses.Count * m.PoseUs / 1_000,
            trianglePasses,
            unpriced);
    }

    /// <summary>
    /// A mesh's address on the contract from its content hash's text, 64 hexadecimal digits: the
    /// first 16 bytes of the digest, as <see cref="ContentHash.ToPresentationAddress"/> makes it.
    /// </summary>
    public static bool TryAddress(string? hex, out UInt128 address)
    {
        address = default;
        if (!ContentHash.TryParse(hex, out var hash))
        {
            return false;
        }

        address = hash.ToPresentationAddress();
        return true;
    }

    /// <summary>
    /// Reads a mesh catalogue: a JSON object from a mesh's content hash, 64 hexadecimal digits, to its
    /// triangles and, for a skinned mesh, its bones. <c>{"82bfb78f...22401": {"triangles": 24606, "bones": 55}}</c>
    /// </summary>
    public static Result<IReadOnlyDictionary<UInt128, MeshFact>> ReadCatalogue(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Result<IReadOnlyDictionary<UInt128, MeshFact>>.Fail(new HearthError(ErrorCode.FormatError, "A mesh catalogue is a JSON object from an address to a mesh's cost.", "meshes"));
            }

            var facts = new Dictionary<UInt128, MeshFact>();
            foreach (var entry in document.RootElement.EnumerateObject())
            {
                if (!TryAddress(entry.Name, out var address) || entry.Value.ValueKind != JsonValueKind.Object)
                {
                    return Result<IReadOnlyDictionary<UInt128, MeshFact>>.Fail(new HearthError(ErrorCode.FormatError, $"\"{entry.Name}\" is not a mesh address in hexadecimal with an object for its cost.", "meshes"));
                }

                long triangles = -1;
                var bones = 0;
                foreach (var field in entry.Value.EnumerateObject())
                {
                    switch (field.Name)
                    {
                        case "triangles" when field.Value.TryGetInt64(out triangles):
                            break;
                        case "bones" when field.Value.TryGetInt32(out bones):
                            break;
                        default:
                            return Result<IReadOnlyDictionary<UInt128, MeshFact>>.Fail(new HearthError(ErrorCode.FormatError, $"A mesh's cost is triangles and bones, and \"{entry.Name}.{field.Name}\" is neither.", "meshes"));
                    }
                }

                if (triangles < 0)
                {
                    return Result<IReadOnlyDictionary<UInt128, MeshFact>>.Fail(new HearthError(ErrorCode.FormatError, $"Mesh \"{entry.Name}\" has no triangles.", "meshes"));
                }

                facts[address] = new MeshFact(triangles, bones);
            }

            return facts;
        }
        catch (JsonException exception)
        {
            return Result<IReadOnlyDictionary<UInt128, MeshFact>>.Fail(new HearthError(ErrorCode.FormatError, $"Invalid JSON: {exception.Message}", "meshes"));
        }
    }
}
