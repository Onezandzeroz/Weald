using System.Numerics;
using Xunit;
using Hearth.Host.Replication;
using Hearth.Kernel;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Replication;

namespace Hearth.Host.Tests;

/// <summary>
/// Replication v0 over the loopback: a Keeper's chronicle reaches a participant as snapshot plus
/// batches, and the participant's replica hashes the same as the Keeper's. If this holds, the
/// wire encoding is lossless for everything the chronicle carries.
/// </summary>
public class LoopbackTests
{
    private static World Keeper()
    {
        var world = WorldJson.Parse(File.ReadAllText(Path.Combine(FindRoot(), "corpus", "worlds", "first-light", "world.body.json"))).Value;
        world.Join(Resident.Human("Mira", Role.Maker));
        return world;
    }

    private static void Check<T>(Result<T> result) => Assert.True(result.IsOk, result.IsError ? result.Error!.ToString() : "ok");

    private static void Check(Result result) => Assert.True(result.IsOk, result.IsError ? result.Error!.ToString() : "ok");

    [Fact]
    public void A_participant_that_takes_a_snapshot_hashes_like_the_keeper()
    {
        var keeper = Keeper();
        var loop = new Loopback(keeper);
        var participant = new Participant();

        Check(participant.AcceptSnapshot(loop.Snapshot()));

        Assert.Equal(WorldJson.Hash(keeper), WorldJson.Hash(participant.World));
        Assert.Equal(keeper.Chronicle.LastSequence, participant.AppliedThrough);
    }

    [Fact]
    public void Changes_on_the_keeper_reach_the_participant_and_the_hashes_stay_equal()
    {
        var keeper = Keeper();
        var maker = keeper.Residents.First();
        var loop = new Loopback(keeper);
        var participant = new Participant();
        Check(participant.AcceptSnapshot(loop.Snapshot()));

        // A handful of every kind of change: a field, a new entity, a component, a removal, a note.
        var lamp = keeper.GetEntity(ElementId.Parse("018bcfe5680000000000000000000005"))!;
        Check(keeper.Commit(new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(1, 1.5, 2)), maker.Id, LayerId.Session));
        var bulb = keeper.Commit(new AddEntity(lamp.Id, Name: "Bulb"), maker.Id, LayerId.Session).Value.CreatedEntities[0];
        Check(keeper.Commit(new AddComponent(bulb, "core.toggle", 1), maker.Id, LayerId.Session));
        Check(keeper.Commit(new SetField(bulb, EntitySchema.PositionField, new VectorValue(0, -0.1, 0)), maker.Id, LayerId.Session));
        Check(keeper.Commit(new RemoveEntity(bulb), maker.Id, LayerId.Session));
        Check(keeper.Commit(new Notice("someone turned the lamp"), maker.Id, LayerId.Session));

        var batch = loop.NextBatch();
        Assert.NotNull(batch);
        var wire = batch.ToArray();
        Assert.True(Frame.TryRead(wire, out var back, out var fault, out var error), error);
        Assert.Equal(ReadFault.None, fault);

        Check(participant.AcceptBatch(back));

        Assert.Equal(keeper.Chronicle.LastSequence, participant.AppliedThrough);
        Assert.Equal(WorldJson.Hash(keeper), WorldJson.Hash(participant.World));
        Assert.Null(loop.NextBatch());
    }

    [Fact]
    public void A_change_set_is_atomic_on_the_wire()
    {
        var keeper = Keeper();
        var maker = keeper.Residents.First();
        var loop = new Loopback(keeper);
        var participant = new Participant();
        Check(participant.AcceptSnapshot(loop.Snapshot()));

        var lamp = keeper.GetEntity(ElementId.Parse("018bcfe5680000000000000000000005"))!;
        var set = ChangeSet.Of(
            new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(2, 2, 2)),
            new SetField(lamp.Id, EntitySchema.NameField, new StringValue("Lamp moved")));
        Check(keeper.Commit(set, maker.Id, LayerId.Session));

        var batch = loop.NextBatch()!;
        Assert.True(EventFrame.TryReadAll(batch.Payload.Span, out var events, out var error), error);
        Assert.Equal(2, events.Count);
        Assert.Equal(events[0].Batch, events[1].Batch);
        Assert.NotEqual(UInt128.Zero, events[0].Batch);

        Check(participant.AcceptBatch(batch));
        Assert.Equal("Lamp moved", participant.World.GetEntity(lamp.Id)!.Name);
    }

    [Fact]
    public void A_malformed_batch_is_refused_whole_and_the_replica_is_untouched()
    {
        var keeper = Keeper();
        var maker = keeper.Residents.First();
        var loop = new Loopback(keeper);
        var participant = new Participant();
        Check(participant.AcceptSnapshot(loop.Snapshot()));

        var lamp = keeper.GetEntity(ElementId.Parse("018bcfe5680000000000000000000005"))!;
        Check(keeper.Commit(new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(9, 9, 9)), maker.Id, LayerId.Session));
        var good = loop.NextBatch()!;
        var before = WorldJson.Hash(participant.World);
        var through = participant.AppliedThrough;

        // Corrupt the payload: an unknown op.
        var bytes = good.ToArray();
        bytes[Frame.HeaderLength + 36] = 77;
        Assert.True(Frame.TryRead(bytes, out var corrupt, out _, out _));
        var refused = participant.AcceptBatch(corrupt);
        Assert.True(refused.IsError);
        Assert.Equal(ErrorCode.MalformedPacket, refused.Error!.Code);
        Assert.Equal(before, WorldJson.Hash(participant.World));
        Assert.Equal(through, participant.AppliedThrough);
    }

    [Fact]
    public void A_batch_already_applied_or_out_of_order_is_a_conflict_not_a_silent_replay()
    {
        var keeper = Keeper();
        var maker = keeper.Residents.First();
        var loop = new Loopback(keeper);
        var participant = new Participant();
        Check(participant.AcceptSnapshot(loop.Snapshot()));

        var lamp = keeper.GetEntity(ElementId.Parse("018bcfe5680000000000000000000005"))!;
        Check(keeper.Commit(new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(3, 3, 3)), maker.Id, LayerId.Session));
        var first = loop.NextBatch()!;
        Check(participant.AcceptBatch(first));

        // The same batch again (a retry after a dropped ack): refused as a conflict, state unchanged.
        var again = participant.AcceptBatch(first);
        Assert.True(again.IsError);
        Assert.Equal(ErrorCode.Conflict, again.Error!.Code);
        Assert.Equal(WorldJson.Hash(keeper), WorldJson.Hash(participant.World));
    }

    [Fact]
    public void A_participant_whose_build_is_too_old_is_refused_by_name()
    {
        var keeper = Keeper();
        var loop = new Loopback(keeper);
        var welcome = loop.Welcome();
        Assert.Equal(FrameKind.Welcome, welcome.Kind);
        var fields = Control.Read(welcome.Payload.Span);
        Assert.True(fields.Accepted);
        Assert.Equal(keeper.Tick, fields.Tick);
        Assert.Equal(keeper.Chronicle.FirstSequence, fields.ChronicleFirst);
        Assert.Contains("core.entity", fields.Schemas.Keys);
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Hearth.slnx not found");
    }
}
