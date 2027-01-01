using Hearth.Kernel.Errors;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Presentation;
using Hearth.Presentation;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>
/// The frame budget rule: a scene's frame is priced from its render packet with the first spike's numbers,
/// names what it cannot price, and must leave a quarter of the frame to spare.
/// </summary>
public class FrameBudgetTests
{
    private const long ReferencePixels = 4032L * 2240L;

    private static UInt128 Hex(string text) => FrameBudget.TryAddress(text, out var address) ? address : throw new FormatException(text);

    private static readonly UInt128 Avatar = Hex("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef");

    private static readonly UInt128 Lamp = Hex("8e8b5254024af1cbc4d4aa05f932a7344b45e5ce95744bc47fab69b35f90c009");

    private static readonly Dictionary<UInt128, MeshFact> Catalogue = new() { [Avatar] = new MeshFact(24_606, 55) };

    private static RenderPacket Scene(params Draw[] draws) => new(RenderPacket.CurrentVersion, 1, 1, 1, PacketFlags.FullReload, draws, [], [], [], []);

    private static IEnumerable<Draw> Crowd(int avatars, DrawFlags flags = DrawFlags.CastsShadow) =>
        Enumerable.Range(0, avatars).Select(i => new Draw((UInt128)(ulong)i, Avatar, Avatar, new float[12], flags));

    [Fact]
    public void The_model_prices_the_recorded_fifty_avatar_frame_within_five_percent()
    {
        // The spike's desktop frame at 50 avatars, recorded on 2026-12-31: 6,151,670 primitives submitted
        // for 5.645 ms of GPU at the median, MSAA 4x at the reference pixels.
        var cost = FrameBudget.Price(Scene([.. Crowd(50)]), Catalogue, ReferencePixels, passes: 5, hertz: 90);

        Assert.Equal(6_151_500, cost.TrianglePasses);
        Assert.InRange(cost.TotalMs, 5.645 * 0.95, 5.645 * 1.05);
        Assert.Equal(FrameVerdict.Within, cost.Verdict);
    }

    [Fact]
    public void The_rule_leaves_a_quarter_of_the_frame_to_spare()
    {
        var twenty = FrameBudget.Price(Scene([.. Crowd(20)]), Catalogue, ReferencePixels, passes: 5, hertz: 90);
        Assert.Equal(11.111, twenty.FrameMs, 3);
        Assert.Equal(8.333, twenty.CeilingMs, 3);
        Assert.Equal(FrameVerdict.Within, twenty.Verdict);

        // Twice the spike's crowd is over the ceiling on the same machine.
        var hundred = FrameBudget.Price(Scene([.. Crowd(100)]), Catalogue, ReferencePixels, passes: 5, hertz: 90);
        Assert.Equal(FrameVerdict.Over, hundred.Verdict);
        Assert.Equal(6.1515, hundred.TriangleMs, 3);
    }

    [Fact]
    public void A_draw_that_casts_no_shadow_is_drawn_once_and_the_room_scales_with_the_pixels()
    {
        var cost = FrameBudget.Price(Scene([.. Crowd(1, DrawFlags.None)]), Catalogue, ReferencePixels / 2, passes: 5, hertz: 72);

        Assert.Equal(24_606, cost.TrianglePasses);
        Assert.Equal(1.25, cost.FixedMs, 3);
        Assert.Equal(1000.0 / 72, cost.FrameMs, 3);
    }

    [Fact]
    public void A_mesh_without_a_cost_is_named_and_the_verdict_says_so()
    {
        var cost = FrameBudget.Price(Scene([.. Crowd(1), new Draw(99, Lamp, Lamp, new float[12], DrawFlags.None)]), Catalogue, ReferencePixels, passes: 2, hertz: 90);

        Assert.Equal([Lamp], cost.Unpriced);
        Assert.Equal(FrameVerdict.Unpriced, cost.Verdict);
    }

    [Fact]
    public void The_catalogue_reads_addresses_and_costs_and_refuses_what_is_not_one()
    {
        const string address = "82bfb78f96359dd31c562e75f0c126cdd9dc635e89a42a3740c9d8cf57228401";
        var read = FrameBudget.ReadCatalogue($"{{\"{address}\": {{\"triangles\": 24606, \"bones\": 55}}}}");
        Assert.True(read.IsOk, read.IsError ? read.Error.ToString() : "ok");
        Assert.Equal(new MeshFact(24_606, 55), read.Value[Hex(address)]);

        foreach (var bad in new[] { "[]", "{\"nothex\": {\"triangles\": 1}}", "{\"82bf\": {\"triangles\": 1}}", $"{{\"{address}\": {{\"weight\": 1}}}}", $"{{\"{address}\": {{\"bones\": 5}}}}", "{" })
        {
            var refused = FrameBudget.ReadCatalogue(bad);
            Assert.True(refused.IsError, bad);
            Assert.Equal(ErrorCode.FormatError, refused.Error!.Code);
        }
    }

    [Fact]
    public void The_corpus_worlds_are_within_the_budget()
    {
        foreach (var world in new[] { "first-light", "door-world" })
        {
            var folder = TestRepo.CorpusPath("worlds", world);
            var loaded = WorldFolder.Load(folder);
            Assert.True(loaded.IsOk, loaded.IsError ? loaded.Error.ToString() : "ok");
            var catalogue = File.Exists(Path.Combine(folder, WorldFolder.MeshesFile))
                ? FrameBudget.ReadCatalogue(File.ReadAllText(Path.Combine(folder, WorldFolder.MeshesFile))).Value
                : new Dictionary<UInt128, MeshFact>();

            var cost = FrameBudget.Price(PacketBuilder.Build(loaded.Value.World, 1, fullReload: true), catalogue, ReferencePixels, passes: 2, hertz: 90);

            Assert.Empty(cost.Unpriced);
            Assert.Equal(FrameVerdict.Within, cost.Verdict);
        }
    }
}
