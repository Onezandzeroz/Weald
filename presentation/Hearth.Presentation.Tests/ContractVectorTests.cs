using System.Numerics;
using System.Text.Json;
using Hearth.Presentation;

namespace Hearth.Presentation.Tests;

/// <summary>
/// Conformance tests for the presentation contract. The vectors under <c>specs/presentation/vectors</c>
/// describe packets in JSON and carry their golden bytes. Any backend, in any language, passes the
/// same vectors. Set HEARTH_WRITE_VECTORS=1 to regenerate the golden bytes after a deliberate
/// contract change; a diff in those files is a protocol change and a review item.
/// </summary>
public class ContractVectorTests
{
    private static string Vectors => Path.Combine(FindRoot(), "specs", "presentation", "vectors");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Hearth.slnx not found");
    }

    [Fact]
    public void Render_packet_vectors_round_trip_byte_for_byte()
    {
        var files = Directory.GetFiles(Vectors, "render-*.json");
        Assert.NotEmpty(files);
        var regenerate = Environment.GetEnvironmentVariable("HEARTH_WRITE_VECTORS") == "1";
        foreach (var file in files)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var root = document.RootElement;
            var packet = ReadPacket(root.GetProperty("packet"));
            var bytes = packet.ToArray();
            var hex = Convert.ToHexStringLower(bytes);

            if (regenerate)
            {
                WriteHex(file, hex);
                continue;
            }

            Assert.Equal(root.GetProperty("hex").GetString(), hex);
            Assert.True(RenderPacket.TryRead(bytes, out var decoded, out var error), error);
            // Records hold float arrays, which compare by reference; re-encoding is the structural check.
            Assert.Equal(bytes, decoded.ToArray());
            Assert.Equal(packet.ByteLength, decoded.ByteLength);
        }
    }

    [Fact]
    public void Input_batch_vectors_round_trip_byte_for_byte()
    {
        var files = Directory.GetFiles(Vectors, "input-*.json");
        Assert.NotEmpty(files);
        var regenerate = Environment.GetEnvironmentVariable("HEARTH_WRITE_VECTORS") == "1";
        foreach (var file in files)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var root = document.RootElement;
            var batch = ReadBatch(root.GetProperty("batch"));
            var bytes = batch.ToArray();
            var hex = Convert.ToHexStringLower(bytes);

            if (regenerate)
            {
                WriteHex(file, hex);
                continue;
            }

            Assert.Equal(root.GetProperty("hex").GetString(), hex);
            Assert.True(InputBatch.TryRead(bytes, out var decoded, out var error), error);
            Assert.Equal(bytes, decoded.ToArray());
            Assert.Equal(batch.Frame, decoded.Frame);
            Assert.Equal(batch.Events.Count, decoded.Events.Count);
        }
    }

    [Fact]
    public void A_renderer_treats_every_packet_as_hostile_input()
    {
        var packet = RenderPacket.Empty(1, 1);
        var bytes = packet.ToArray();

        Assert.False(RenderPacket.TryRead(bytes.AsSpan(0, RenderPacket.HeaderLength - 1), out _, out var short_));
        Assert.Contains("shorter than the", short_);

        var wrongVersion = (byte[])bytes.Clone();
        wrongVersion[0] = 9;
        Assert.False(RenderPacket.TryRead(wrongVersion, out _, out var version));
        Assert.Contains("version 9", version);

        // A header that lies about its counts must not read past the buffer.
        var lying = (byte[])bytes.Clone();
        lying[RenderPacket.HeaderLength - 2] = 0x10;
        Assert.False(RenderPacket.TryRead(lying, out _, out var counts));
        Assert.Contains("only", counts);

        Assert.False(RenderPacket.TryRead([], out _, out var empty));
        Assert.NotNull(empty);

        var full = new RenderPacket(1, 5, 300, 2, PacketFlags.FullReload,
            [new Draw(UInt128.Parse("1"), UInt128.Parse("2"), UInt128.Parse("3"), new float[12], DrawFlags.CastsShadow | DrawFlags.Transparent)],
            [new Light(UInt128.Parse("4"), LightKind.Spot, [1, 2, 3], [0, -1, 0], [1, 0.5f, 0.25f], 12.5f, 45f)],
            [new Pose(UInt128.Parse("5"), 7, [0, 0, 0, 1], [1, 2, 3])],
            [new UiTexture(UInt128.Parse("6"), UInt128.Parse("7"), [0, 0, 1, 1])],
            [new ParticleState(UInt128.Parse("8"), UInt128.Parse("9"), [4, 5, 6])]);
        Assert.True(RenderPacket.TryRead(full.ToArray(), out var back, out var ok));
        Assert.Equal(full.ToArray(), back.ToArray());
        Assert.Null(ok);
        Assert.Equal(RenderPacket.HeaderLength + Draw.ByteLength + Light.ByteLength + Pose.ByteLength + UiTexture.ByteLength + ParticleState.ByteLength, full.ByteLength);
    }

    [Fact]
    public void Input_payloads_are_bounded_before_they_are_read()
    {
        var batch = new InputBatch(3, [new InputEvent(Device.RightHand, 7, InputKind.Text, 99, "hi"u8.ToArray())]);
        var bytes = batch.ToArray();
        var lying = (byte[])bytes.Clone();
        lying[^1] = 0xff;
        lying[^2] = 0xff;
        Assert.False(InputBatch.TryRead(lying.AsSpan(0, lying.Length - 1), out _, out var error));
        Assert.Contains("remain", error);
        Assert.True(InputBatch.TryRead(bytes, out var back, out var ok));
        Assert.Equal("hi", System.Text.Encoding.UTF8.GetString(back.Events[0].Payload.Span));
        Assert.Null(ok);
    }

    private static void WriteHex(string file, string hex)
    {
        var text = File.ReadAllText(file);
        var start = text.IndexOf("\"hex\":", StringComparison.Ordinal) + 6;
        var open = text.IndexOf('"', start);
        var close = text.IndexOf('"', open + 1);
        text = text[..open] + "\"" + hex + "\"" + text[(close + 1)..];
        File.WriteAllText(file, text);
    }

    private static UInt128 Id(JsonElement e, string name) => UInt128.Parse(e.GetProperty(name).GetString()!.Replace("0x", string.Empty), System.Globalization.NumberStyles.HexNumber);

    private static float[] Floats(JsonElement e, string name) => e.GetProperty(name).EnumerateArray().Select(static v => v.GetSingle()).ToArray();

    private static T[] List<T>(JsonElement e, string name, Func<JsonElement, T> read) =>
        e.TryGetProperty(name, out var array) ? array.EnumerateArray().Select(read).ToArray() : [];

    private static RenderPacket ReadPacket(JsonElement e) => new(
        (ushort)(e.TryGetProperty("version", out var v) ? v.GetInt32() : RenderPacket.CurrentVersion),
        e.GetProperty("frame").GetUInt64(),
        e.GetProperty("tick").GetUInt64(),
        e.GetProperty("viewCount").GetByte(),
        ParseFlags<PacketFlags>(e),
        List(e, "draws", d => new Draw(Id(d, "entityId"), Id(d, "meshHash"), Id(d, "materialHash"), Floats(d, "transform"), ParseFlags<DrawFlags>(d))),
        List(e, "lights", l => new Light(Id(l, "entityId"), Enum.Parse<LightKind>(l.GetProperty("kind").GetString()!, true), Floats(l, "position"), Floats(l, "direction"), Floats(l, "color"), l.GetProperty("range").GetSingle(), l.GetProperty("angle").GetSingle())),
        List(e, "poses", p => new Pose(Id(p, "entityId"), p.GetProperty("boneId").GetUInt32(), Floats(p, "localRotation"), Floats(p, "localPosition"))),
        List(e, "ui", u => new UiTexture(Id(u, "panelId"), Id(u, "textureHash"), Floats(u, "rect"))),
        List(e, "particles", p => new ParticleState(Id(p, "systemId"), Id(p, "stateHash"), Floats(p, "position"))));

    private static InputBatch ReadBatch(JsonElement e) => new(
        e.GetProperty("frame").GetUInt64(),
        List(e, "events", ev => new InputEvent(Enum.Parse<Device>(ev.GetProperty("device").GetString()!, true), ev.GetProperty("control").GetUInt16(), Enum.Parse<InputKind>(ev.GetProperty("kind").GetString()!, true), ev.GetProperty("timestamp").GetUInt64(), Convert.FromHexString(ev.GetProperty("payloadHex").GetString()!))));

    private static T ParseFlags<T>(JsonElement e)
        where T : struct, Enum
    {
        if (!e.TryGetProperty("flags", out var flags))
        {
            return default;
        }

        // Enum.Parse accepts the comma-separated names the vectors use.
        return Enum.Parse<T>(flags.GetString()!, true);
    }
}
