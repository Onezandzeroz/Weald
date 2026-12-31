using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Values;
using Hearth.Replication;

namespace Hearth.Host.Replication;

/// <summary>Converts between the kernel's chronicle events and the wire encoding. Values travel as their canonical JSON.</summary>
public static class EventCodec
{
    public static EventFrame Encode(ChronicleEvent e) => new(
        e.Sequence,
        e.Tick,
        To128(e.Actor.Id),
        (uint)e.Layer.Value,
        e.Kind switch
        {
            OpKind.SetField => EventOp.SetField,
            OpKind.AddEntity => EventOp.AddEntity,
            OpKind.RemoveEntity => EventOp.RemoveEntity,
            OpKind.AddComponent => EventOp.AddComponent,
            OpKind.RemoveComponent => EventOp.RemoveComponent,
            _ => EventOp.Notice,
        },
        To128(e.Target),
        (uint)e.FieldId,
        Bytes(e.Before),
        Bytes(e.After),
        e.Note is null ? ReadOnlyMemory<byte>.Empty : Encoding.UTF8.GetBytes(e.Note),
        GuidTo128(e.Batch));

    public static Result<ChronicleEvent> Decode(EventFrame f)
    {
        Value? Read(ReadOnlyMemory<byte> bytes, string what)
        {
            if (bytes.Length == 0)
            {
                return null;
            }

            var json = Encoding.UTF8.GetString(bytes.Span);
            var read = ValueJson.Read(System.Text.Json.JsonDocument.Parse(json).RootElement, null, what);
            return read.IsOk ? read.Value : null;
        }

        var before = Read(f.Before, "before");
        var after = Read(f.After, "after");
        return new ChronicleEvent
        {
            Sequence = f.Sequence,
            Tick = f.Tick,
            Actor = new ResidentId(From128(f.Actor)),
            Layer = new LayerId((int)f.Layer),
            Kind = f.Op switch
            {
                EventOp.SetField => OpKind.SetField,
                EventOp.AddEntity => OpKind.AddEntity,
                EventOp.RemoveEntity => OpKind.RemoveEntity,
                EventOp.AddComponent => OpKind.AddComponent,
                EventOp.RemoveComponent => OpKind.RemoveComponent,
                _ => OpKind.Notice,
            },
            Target = From128(f.Target),
            FieldId = (int)f.FieldId,
            Before = before,
            After = after,
            Batch = From128ToGuid(f.Batch),
            Note = f.Note.Length == 0 ? null : Encoding.UTF8.GetString(f.Note.Span),
        };
    }

    private static ReadOnlyMemory<byte> Bytes(Value? value) => value is null ? ReadOnlyMemory<byte>.Empty : Encoding.UTF8.GetBytes(value.ToJson());

    private static UInt128 To128(ElementId id) => new(id.Upper, id.Lower);

    private static ElementId From128(UInt128 id) => new((ulong)(id >> 64), (ulong)id);

    private static UInt128 GuidTo128(Guid guid)
    {
        Span<byte> bytes = stackalloc byte[16];
        guid.TryWriteBytes(bytes);
        return new UInt128(BinaryPrimitives.ReadUInt64LittleEndian(bytes[8..]), BinaryPrimitives.ReadUInt64LittleEndian(bytes));
    }

    private static Guid From128ToGuid(UInt128 value)
    {
        Span<byte> bytes = stackalloc byte[16];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, (ulong)value);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[8..], (ulong)(value >> 64));
        return new Guid(bytes);
    }
}

/// <summary>
/// An in-process replication path with no network: the Keeper's chronicle on one side, a
/// participant's replica on the other, the spec's envelope between them. It exists so the whole
/// protocol is tested without sockets, and so an agent runtime inside a host can be a participant
/// of its own host.
/// </summary>
public sealed class Loopback
{
    private readonly World _keeper;

    private ulong _lastSent;

    public Loopback(World keeper)
    {
        _keeper = keeper;
    }

    public World Keeper => _keeper;

    /// <summary>The last chronicle sequence this loopback has put on the wire.</summary>
    public ulong LastSent => _lastSent;

    /// <summary>Builds the handshake a Keeper sends a joining participant.</summary>
    public Frame Welcome(ulong lastApplied = 0)
    {
        // One fingerprint per schema name: the newest version this build knows.
        var schemas = _keeper.Schemas.All.GroupBy(static s => s.Name, StringComparer.Ordinal)
            .ToDictionary(static g => g.Key, static g => g.OrderByDescending(static s => s.Major).ThenByDescending(static s => s.Minor).First().Fingerprint.ToString(), StringComparer.Ordinal);
        return new Frame(Channel.Control, FrameKind.Welcome, FrameFlags.None, 0, lastApplied, _keeper.Tick, Control.Welcome(true, Program.Version, _keeper.Tick, _keeper.Chronicle.FirstSequence, _keeper.Chronicle.LastSequence, schemas));
    }

    /// <summary>Builds the snapshot of the whole world. In v0 the relevance set is everything.</summary>
    public Frame Snapshot() => new(Channel.Control, FrameKind.Snapshot, FrameFlags.None, _keeper.Chronicle.LastSequence, 0, _keeper.Tick, WorldJson.SerializeToUtf8(_keeper));

    /// <summary>
    /// Builds the next batch: every chronicle event after the last one sent. An empty batch is
    /// returned as null so a sender does not put an empty frame on the wire.
    /// </summary>
    public Frame? NextBatch()
    {
        var events = _keeper.Chronicle.Since(_lastSent).ToArray();
        if (events.Length == 0)
        {
            return null;
        }

        var payload = new byte[events.Sum(static e => EventCodec.Encode(e).ByteLength)];
        var position = 0;
        foreach (var e in events)
        {
            var encoded = EventCodec.Encode(e);
            encoded.Write(payload.AsSpan(position));
            position += encoded.ByteLength;
            _lastSent = e.Sequence;
        }

        return new Frame(Channel.Content, FrameKind.Batch, FrameFlags.None, _lastSent, 0, _keeper.Tick, payload);
    }
}

/// <summary>A participant's end of the loopback: it applies what it receives through its own front door.</summary>
public sealed class Participant
{
    public Participant()
    {
        World = World.Create();
    }

    public World World { get; private set; }

    public ulong AppliedThrough { get; private set; }

    public Result AcceptSnapshot(Frame frame)
    {
        if (frame.Kind != FrameKind.Snapshot)
        {
            return Result.Fail(new HearthError(ErrorCode.FormatError, $"Expected a snapshot, got {frame.Kind}.", "kind"));
        }

        var parsed = WorldJson.Parse(Encoding.UTF8.GetString(frame.Payload.Span));
        if (parsed.IsError)
        {
            return Result.Fail(parsed.Error!);
        }

        World = parsed.Value;
        AppliedThrough = frame.Sequence;
        return Result.Ok();
    }

    /// <summary>Applies a batch. A malformed batch is refused whole and the replica is left untouched.</summary>
    public Result AcceptBatch(Frame frame)
    {
        if (frame.Kind != FrameKind.Batch)
        {
            return Result.Fail(new HearthError(ErrorCode.FormatError, $"Expected a batch, got {frame.Kind}.", "kind"));
        }

        if (frame.Sequence <= AppliedThrough)
        {
            return Result.Fail(new HearthError(ErrorCode.Conflict, $"Batch {frame.Sequence} was already applied through {AppliedThrough}.", "sequence"));
        }

        if (!EventFrame.TryReadAll(frame.Payload.Span, out var events, out var error))
        {
            return Result.Fail(new HearthError(ErrorCode.MalformedPacket, error ?? "The batch could not be read.", "payload"));
        }

        var decoded = new List<ChronicleEvent>();
        foreach (var f in events)
        {
            var d = EventCodec.Decode(f);
            if (d.IsError)
            {
                return Result.Fail(d.Error!);
            }

            decoded.Add(d.Value);
        }

        // Apply through the front door's replay path: the same code a Keeper uses to rebuild.
        var replayed = World.Replay(decoded);
        if (replayed.IsError)
        {
            return replayed;
        }

        AppliedThrough = frame.Sequence;
        return Result.Ok();
    }
}
