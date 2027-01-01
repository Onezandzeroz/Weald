using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Record = Hearth.Kernel.Persistence.Record;

namespace Hearth.Kernel.Tests;

/// <summary>
/// A record is the unit of storage: a world's canonical body plus who made it, with what, and under
/// what terms. These tests cover the envelope, the engine range, and the two stores that make cloud
/// optional.
/// </summary>
public class RecordTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "hearth-records-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void A_record_holds_a_world_and_loads_it_back_identically()
    {
        var (world, maker, room) = Scene.Build();
        var chair = Scene.Add(world, room.Id, "Chair", maker.Id);
        Scene.Set(world, chair.Id, EntitySchema.PositionField, new VectorValue(1, 2, 3), maker.Id);

        var record = Record.FromWorld(world, "First room", maker.Id);
        var back = record.LoadWorld().Value;

        Assert.Equal(WorldJson.Hash(world), WorldJson.Hash(back));
        Assert.Equal(WorldJson.DocumentHash(world), record.ContentHash);
        Assert.Equal(RecordKind.World, record.Kind);
        Assert.Single(record.History);
        Assert.Equal("created", record.History[0].Message);
        Assert.Equal(Provenance.HumanMade, record.Provenance);
    }

    [Fact]
    public void A_new_version_extends_the_history_and_keeps_the_previous_hash()
    {
        var (world, maker, room) = Scene.Build();
        var record = Record.FromWorld(world, "Room", maker.Id);
        var firstHash = record.ContentHash;
        var chair = Scene.Add(world, room.Id, "Chair", maker.Id);
        var second = record.WithBody(WorldJson.Serialize(world), maker.Id, "added a chair");

        Assert.Equal(2, second.History.Count);
        Assert.Equal(firstHash, second.History[0].Hash);
        Assert.Equal(second.ContentHash, second.History[1].Hash);
        Assert.NotEqual(firstHash, second.ContentHash);
        Assert.Equal("added a chair", second.History[1].Message);
        Assert.Equal(chair.Name, second.LoadWorld().Value.GetEntity(chair.Id)!.Name);
    }

    [Fact]
    public void Provenance_records_whether_a_person_or_an_agent_made_the_record()
    {
        var (world, maker, _) = Scene.Build();
        var made = Record.FromWorld(world, "Hand built", maker.Id, provenance: Provenance.HumanMade);
        var generated = Record.FromWorld(world, "Generated", maker.Id, provenance: Provenance.AiGenerated("scout", "shapesmith"));

        Assert.Equal("human_made", made.Provenance.Origin);
        Assert.Equal("ai_generated", generated.Provenance.Origin);
        Assert.Equal(["scout", "shapesmith"], generated.Provenance.Tools);
        var parsed = Record.Parse(generated.ToJson()).Value;
        Assert.Equal("ai_generated", parsed.Provenance.Origin);
        Assert.Equal(["scout", "shapesmith"], parsed.Provenance.Tools);
    }

    [Fact]
    public void The_engine_range_admits_a_matching_build_and_rejects_one_outside_it()
    {
        var (world, maker, _) = Scene.Build();
        var record = Record.FromWorld(world, "Range", maker.Id) with { EngineRange = (0, 1) };

        Assert.True(record.CheckEngine(WorldJson.FormatVersion).IsOk);
        var rejected = record.CheckEngine(5);
        Assert.True(rejected.IsError, "a build outside the range must be refused");
        var error = rejected.Error!;
        Assert.Equal(ErrorCode.EngineRangeRejected, error.Code);
        Assert.Equal("engineRange", error.Path);
        Assert.Equal("5", error.Details["build"]);
    }

    [Fact]
    public void A_record_from_a_build_whose_format_is_too_new_can_be_listed_but_its_world_is_refused()
    {
        var (world, maker, _) = Scene.Build();
        var json = Record.FromWorld(world, "Future", maker.Id) with { EngineRange = (7, 8) };
        var parsed = Record.Parse(json.ToJson());
        Assert.True(parsed.IsOk, "the envelope still reads");

        var loaded = parsed.Value.LoadWorld();
        Assert.True(loaded.IsError, "a world this build cannot read must be refused");
        Assert.Equal(ErrorCode.EngineRangeRejected, loaded.Error!.Code);
        Assert.Equal("engineRange", loaded.Error.Path);
        Assert.Equal(WorldJson.FormatVersion.ToString(), loaded.Error["build"]);
    }

    [Fact]
    public void The_in_memory_store_puts_gets_lists_and_deletes()
    {
        var (world, maker, _) = Scene.Build();
        var store = new InMemoryRecordStore();
        var room = Record.FromWorld(world, "Room", maker.Id);
        var saved = store.Put(room).Value;

        Assert.Equal(room.Id, saved.Id);
        Assert.Equal(room.ContentHash, store.Get(room.Id).Value.ContentHash);
        Assert.Equal(["Room"], store.List().Select(static r => r.Name));
        Assert.Empty(store.List(RecordKind.Avatar));

        Assert.True(store.Delete(room.Id).IsOk);
        Assert.Equal(ErrorCode.NotFound, store.Get(room.Id).Error.Code);
    }

    [Fact]
    public void The_disk_store_writes_one_file_per_record_and_reads_it_back()
    {
        var (world, maker, _) = Scene.Build();
        var store = new DiskRecordStore(_folder);
        var room = Record.FromWorld(world, "Room", maker.Id);
        var lamp = Record.FromWorld(world, "Lamp", maker.Id, RecordKind.Prototype);
        store.Put(room);
        store.Put(lamp);

        Assert.Equal(2, Directory.GetFiles(_folder, "*.record.json").Length);
        Assert.Equal(room.ContentHash, store.Get(room.Id).Value.ContentHash);
        Assert.Equal(["Room"], store.List(RecordKind.World).Select(static r => r.Name));
        Assert.Equal(["Lamp"], store.List(RecordKind.Prototype).Select(static r => r.Name));
        Assert.Equal(WorldJson.Hash(room.LoadWorld().Value), WorldJson.Hash(store.Get(room.Id).Value.LoadWorld().Value));
        Assert.False(File.Exists(Path.Combine(_folder, room.Id + ".record.json.tmp")));
    }

    [Fact]
    public void A_read_only_record_cannot_be_overwritten_on_disk()
    {
        var (world, maker, _) = Scene.Build();
        var store = new DiskRecordStore(_folder);
        var frozen = Record.FromWorld(world, "Frozen", maker.Id) with { ReadOnly = true };
        store.Put(frozen);

        var same = store.Put(frozen);
        Assert.True(same.IsOk);

        var changed = store.Put(frozen.WithBody("{}" , maker.Id, "tamper"));
        Assert.True(changed.IsError);
        Assert.Equal(ErrorCode.PermissionDenied, changed.Error.Code);
        Assert.Equal("record.save", changed.Error.Details["scope"]);
        Assert.Equal(frozen.ContentHash, store.Get(frozen.Id).Value.ContentHash);
    }
}
