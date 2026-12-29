using Xunit;
using System.Numerics;
using System.Text;
using Hearth.Replication;

namespace Hearth.Replication.Tests;

/// <summary>
/// The replication envelope against the spec under specs/replication. Everything a reader
/// receives is hostile, so every refusal is tested with the bytes that cause it.
/// </summary>
public class EnvelopeTests
{
    private static byte[] Text(string s) => Encoding.UTF8.GetBytes(s);

    private static ReadOnlyMemory<byte> Empty => ReadOnlyMemory<byte>.Empty;

    [Fact]
    public void A_frame_round_trips_byte_for_byte()
    {
        var frame = new Frame(Channel.Content, FrameKind.Batch, FrameFlags.None, 412, 400, 600, Text("payload"));
        var bytes = frame.ToArray();
        Assert.Equal(Frame.HeaderLength + 7, bytes.Length);

        Assert.True(Frame.TryRead(bytes, out var back, out var fault, out var error), error);
        Assert.Equal(ReadFault.None, fault);
        Assert.Equal(frame, back with { Payload = frame.Payload });
        Assert.Equal(frame.Sequence, back.Sequence);
        Assert.Equal(frame.Ack, back.Ack);
        Assert.Equal(frame.Tick, back.Tick);
        Assert.Equal("payload", Encoding.UTF8.GetString(back.Payload.Span));
    }

    [Fact]
    public void Every_hostile_frame_is_refused_by_name()
    {
        var good = new Frame(Channel.Control, FrameKind.Hello, FrameFlags.None, 0, 0, 0, Text("{}")).ToArray();

        Assert.Equal(ReadFault.TooShort, Fault(good.AsSpan(0, Frame.HeaderLength - 1)));
        var version = (byte[])good.Clone(); version[0] = 9;
        Assert.Equal(ReadFault.Version, Fault(version));
        var channel = (byte[])good.Clone(); channel[1] = 7;
        Assert.Equal(ReadFault.UnknownChannel, Fault(channel));
        var kind = (byte[])good.Clone(); kind[2] = 200;
        Assert.Equal(ReadFault.UnknownKind, Fault(kind));
        var flags = (byte[])good.Clone(); flags[3] = 0x80;
        Assert.Equal(ReadFault.ReservedFlag, Fault(flags));
        var huge = (byte[])good.Clone(); huge[31] = 0xff; huge[30] = 0xff;
        Assert.Equal(ReadFault.TooLarge, Fault(huge));
        var lying = (byte[])good.Clone(); lying[28] = 0x40;
        Assert.Equal(ReadFault.LengthBeyondBytes, Fault(lying));
    }

    [Fact]
    public void Stream_and_intent_frames_are_refused_by_name_not_guessed()
    {
        var stream = new Frame(Channel.Stream, FrameKind.Stream, FrameFlags.None, 1, 0, 1, Empty).ToArray();
        Assert.Equal(ReadFault.NotImplemented, Fault(stream));
        var intent = new Frame(Channel.Intent, FrameKind.Intent, FrameFlags.None, 1, 0, 1, Empty).ToArray();
        Assert.Equal(ReadFault.NotImplemented, Fault(intent));
        var compressed = new Frame(Channel.Content, FrameKind.Batch, FrameFlags.Compressed, 1, 0, 1, Empty).ToArray();
        Assert.Equal(ReadFault.NotImplemented, Fault(compressed));
    }

    [Fact]
    public void An_event_round_trips_with_its_values_as_canonical_bytes()
    {
        var e = new EventFrame(7, 60, UInt128.Parse("123"), 1, EventOp.SetField, UInt128.Parse("456"), 6, Text("""[1,2,3]"""), Text("""[4,5,6]"""), Text("moved"), UInt128.Parse("777"));
        var bytes = e.ToArray();
        Assert.Equal(e.ByteLength, bytes.Length);

        Assert.True(EventFrame.TryRead(bytes, out var back, out var consumed, out var error), error);
        Assert.Equal(bytes.Length, consumed);
        Assert.Equal(e.Sequence, back.Sequence);
        Assert.Equal(e.Actor, back.Actor);
        Assert.Equal(e.Op, back.Op);
        Assert.Equal(e.Target, back.Target);
        Assert.Equal(e.FieldId, back.FieldId);
        Assert.Equal("""[1,2,3]""", Encoding.UTF8.GetString(back.Before.Span));
        Assert.Equal("moved", Encoding.UTF8.GetString(back.Note.Span));
        Assert.Equal(UInt128.Parse("777"), back.Batch);
    }

    [Fact]
    public void A_batch_with_one_malformed_event_is_refused_whole()
    {
        var a = new EventFrame(1, 1, 1, 0, EventOp.AddEntity, 2, 0, Empty, Empty, Empty, 1).ToArray();
        var b = new EventFrame(2, 1, 1, 0, EventOp.SetField, 2, 4, Empty, Text("\"x\""), Empty, 2).ToArray();
        byte[] good = [.. a, .. b];
        Assert.True(EventFrame.TryReadAll(good, out var events, out var error), error);
        Assert.Equal(2, events.Count);
        Assert.Equal(EventOp.SetField, events[1].Op);

        // Truncate inside the second event's value: the batch is refused, and the first event is not handed back either.
        var truncated = good[..^20];
        Assert.False(EventFrame.TryReadAll(truncated, out var none, out var why));
        Assert.Empty(none);
        Assert.Contains("remain", why);

        // Truncate inside the batch id: refused by name too.
        var noBatch = good[..^3];
        Assert.False(EventFrame.TryReadAll(noBatch, out _, out var batchWhy));
        Assert.Contains("batch id", batchWhy);

        // An unknown op anywhere refuses the batch.
        var badOp = (byte[])good.Clone(); badOp[a.Length + 36] = 9;
        Assert.False(EventFrame.TryReadAll(badOp, out _, out var opWhy));
        Assert.Contains("not defined", opWhy);
    }

    [Fact]
    public void An_event_whose_value_is_too_large_for_the_wire_is_refused_at_write_time()
    {
        var tooBig = new byte[70_000];
        var e = new EventFrame(1, 1, 1, 0, EventOp.SetField, 2, 4, Empty, tooBig, Empty, 1);
        Assert.Throws<InvalidOperationException>(() => e.ToArray());
    }

    [Fact]
    public void Control_payloads_carry_the_fields_the_spec_names_and_ignore_what_they_do_not_know()
    {
        var schemas = new Dictionary<string, string> { ["core.entity"] = "aaa", ["core.mesh"] = "bbb" };
        var hello = Control.Hello("participant", "hearth 0.1.0", schemas, ["drafts", "preview"], lastApplied: 411);
        var read = Control.Read(hello);
        Assert.Equal("participant", read.Role);
        Assert.Equal("hearth 0.1.0", read.Build);
        Assert.Equal(411ul, read.LastApplied);
        Assert.Equal("aaa", read.Schemas["core.entity"]);
        Assert.Equal(["core.entity", "core.mesh"], read.Schemas.Keys.Order());

        var welcome = Control.Welcome(true, "0.1.0", 600, 1, 412, schemas);
        var w = Control.Read(welcome);
        Assert.True(w.Accepted);
        Assert.Equal(600ul, w.Tick);
        Assert.Equal(1ul, w.ChronicleFirst);
        Assert.Equal(412ul, w.ChronicleLast);

        var refused = Control.Read(Control.Refused("EngineRangeRejected", "too old", "0.1.0"));
        Assert.Equal("EngineRangeRejected", refused.Code);
        Assert.Equal("too old", refused.Message);
        Assert.Equal("0.1.0", refused.MinBuild);

        // A later version adds a member; this reader ignores it.
        var later = Encoding.UTF8.GetBytes("""{"role":"observer","build":"x","favouriteColour":"teal"}""");
        Assert.Equal("observer", Control.Read(later).Role);
    }

    [Fact]
    public void The_header_layout_is_what_the_spec_says()
    {
        var f = new Frame(Channel.Control, FrameKind.Welcome, FrameFlags.None, 0x0102030405060708, 0x1112131415161718, 0x2122232425262728, new byte[] { 0xaa }).ToArray();
        Assert.Equal(0, f[0]);
        Assert.Equal(3, f[1]);
        Assert.Equal(1, f[2]);
        Assert.Equal(0, f[3]);
        Assert.Equal(0x08ul, f[4]);
        Assert.Equal(0x01ul, f[11]);
        Assert.Equal(0x18ul, f[12]);
        Assert.Equal(0x11ul, f[19]);
        Assert.Equal(0x28ul, f[20]);
        Assert.Equal(0x21ul, f[27]);
        Assert.Equal(1u, f[28]);
        Assert.Equal(0xaa, f[32]);
    }

    private static ReadFault Fault(ReadOnlySpan<byte> bytes)
    {
        Assert.False(Frame.TryRead(bytes, out _, out var fault, out var error));
        Assert.False(string.IsNullOrEmpty(error));
        return fault;
    }
}
