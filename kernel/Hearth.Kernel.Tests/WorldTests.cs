using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

/// <summary>A small scene built through the front door, shared by the model tests.</summary>
internal static class Scene
{
    public static (World World, Resident Maker, Entity Room) Build()
    {
        var world = World.Create();
        var maker = Resident.Human("Mira", Role.Maker);
        world.Join(maker);
        var room = Add(world, world.Root, "Room", maker.Id);
        return (world, maker, room);
    }

    public static Entity Add(World world, ElementId parent, string name, ResidentId actor, LayerId? layer = null)
    {
        var receipt = world.Commit(new AddEntity(parent, Name: name), actor, layer ?? LayerId.Session).Value;
        return world.GetEntity(receipt.CreatedEntities[0])!;
    }

    public static Component Attach(World world, Entity entity, string schema, ResidentId actor, LayerId? layer = null, IReadOnlyDictionary<int, Value>? fields = null, int major = 1)
    {
        var receipt = world.Commit(new AddComponent(entity.Id, schema, major, fields), actor, layer ?? LayerId.Session).Value;
        return world.GetComponent(receipt.CreatedComponents[0])!;
    }

    public static void Set(World world, ElementId holder, int fieldId, Value value, ResidentId actor, LayerId? layer = null, string? note = null)
    {
        var result = world.Commit(new SetField(holder, fieldId, value) { Note = note }, actor, layer ?? LayerId.Session);
        Assert.True(result.IsOk, result.IsError ? result.Error.ToString() : "ok");
    }

    public static int Field(Schema schema, string name) => schema.Field(name)!.Id;
}

public class WorldTests
{
    [Fact]
    public void A_new_entity_gets_schema_defaults_and_a_place_in_the_tree()
    {
        var (world, maker, room) = Scene.Build();

        Assert.Equal("Room", room.Name);
        Assert.Equal(world.Root, room.Parent);
        Assert.True(room.Active);
        Assert.Equal(EntitySchema.DefaultPosition, room.Position);
        Assert.Equal(EntitySchema.DefaultScale, room.Scale);
        Assert.Empty(room.Children);
        Assert.Contains(room.Id, world.GetEntity(world.Root)!.Children);
        Assert.Equal(world.Root, world.Descendants(world.Root).First().Id);
        Assert.Equal(2, world.EntityCount);
        Assert.Equal($"#{world.Root.ToShortString()}/Room", world.PathOf(room.Id));
    }

    [Fact]
    public void Every_write_lands_in_the_chronicle_with_actor_layer_and_batch()
    {
        var (world, maker, room) = Scene.Build();
        var light = Scene.Attach(world, room, "core.light", maker.Id);
        var before = world.Chronicle.LastSequence;
        var schema = light.Schema!;
        var colorId = Scene.Field(schema, "color");
        var rangeId = Scene.Field(schema, "range");

        var receipt = world.Commit(ChangeSet.Of(
            new SetField(light.Id, colorId, new ColorValue(1, 0, 0, 1)),
            new SetField(light.Id, rangeId, new FloatValue(25))), maker.Id, LayerId.Session).Value;

        var events = world.Chronicle.Since(before).ToList();
        Assert.Equal(2, events.Count);
        Assert.All(events, e => Assert.Equal(maker.Id, e.Actor));
        Assert.All(events, e => Assert.Equal(LayerId.Session, e.Layer));
        Assert.All(events, e => Assert.Equal(receipt.Batch, e.Batch));
        Assert.Equal(receipt.FirstSequence, events[0].Sequence);
        Assert.Equal(receipt.LastSequence, events[1].Sequence);
        Assert.Equal(new ColorValue(1, 1, 1, 1), events[0].Before);
        Assert.Equal(new ColorValue(1, 0, 0, 1), events[0].After);
        Assert.Equal(2, receipt.Changes);
        Assert.Equal(2, world.TakeReplicationBatch().Count(e => e.Batch == receipt.Batch));
    }

    [Fact]
    public void Writing_the_same_value_changes_nothing_and_logs_nothing()
    {
        var (world, maker, room) = Scene.Build();
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        var before = world.Chronicle.LastSequence;

        var receipt = world.Commit(new SetField(room.Id, nameId, new StringValue("Room")), maker.Id, LayerId.Session).Value;

        Assert.Equal(0, receipt.Changes);
        Assert.Equal(before, world.Chronicle.LastSequence);
    }

    [Fact]
    public void A_change_set_is_atomic()
    {
        var (world, maker, room) = Scene.Build();
        var schema = world.SchemaOf(room.Id)!;
        var nameId = Scene.Field(schema, "name");
        var scaleId = Scene.Field(schema, "scale");
        var before = world.Chronicle.LastSequence;

        var result = world.Commit(ChangeSet.Of(
            new SetField(room.Id, nameId, new StringValue("Hall")),
            new SetField(room.Id, scaleId, new StringValue("big"))), maker.Id, LayerId.Session);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, result.Error.Code);
        Assert.Equal($"#{world.Root.ToShortString()}/Room/scale", result.Error.Path);
        Assert.Equal("Room", room.Name);
        Assert.Equal(before, world.Chronicle.LastSequence);
    }

    [Fact]
    public void Reparenting_moves_the_entity_and_breaks_no_reference()
    {
        var (world, maker, room) = Scene.Build();
        var hall = Scene.Add(world, world.Root, "Hall", maker.Id);
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var light = Scene.Attach(world, lamp, "core.light", maker.Id);
        var toggle = Scene.Attach(world, lamp, "core.toggle", maker.Id);
        var switchField = Scene.Field(light.Schema!, "kind");
        _ = switchField;
        var lampSwitch = Scene.Field(toggle.Schema!, "isOn");
        Scene.Set(world, toggle.Id, lampSwitch, new BoolValue(true), maker.Id);

        var parentField = EntitySchema.ParentField;
        Scene.Set(world, lamp.Id, parentField, new RefValue(hall.Id), maker.Id);

        Assert.Equal(hall.Id, lamp.Parent);
        Assert.Contains(lamp.Id, hall.Children);
        Assert.DoesNotContain(lamp.Id, room.Children);
        Assert.NotNull(world.GetComponent(toggle.Id));
        Assert.True(world.Read(toggle.Id, lampSwitch).IsOk);
    }

    [Fact]
    public void Parenting_an_entity_under_its_own_subtree_is_a_typed_cycle_error()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);

        var result = world.Commit(new SetField(lamp.Id, EntitySchema.ParentField, new RefValue(lamp.Id)), maker.Id, LayerId.Session);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.CycleDetected, result.Error.Code);
    }

    [Fact]
    public void Unknown_field_ids_are_refused_with_the_schema_version()
    {
        var (world, maker, room) = Scene.Build();
        var light = Scene.Attach(world, room, "core.light", maker.Id);

        var result = world.Commit(new SetField(light.Id, 999, new BoolValue(true)), maker.Id, LayerId.Session);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, result.Error.Code);
        Assert.Equal("core.light v1.0", result.Error["schema"]);
    }

    [Fact]
    public void Dormant_components_keep_their_bytes_take_no_part_and_refuse_writes()
    {
        var (world, maker, room) = Scene.Build();
        var exotic = Scene.Attach(world, room, "vendor.exotic", maker.Id, fields: new Dictionary<int, Value> { [1] = new StringValue("keep me") });

        Assert.True(exotic.Dormant);
        Assert.Equal("vendor.exotic", exotic.SchemaName);
        Assert.Equal(new RawValue("""{"kind":"string","value":"keep me"}"""), exotic.Fields.Get(1));

        var write = world.Commit(new SetField(exotic.Id, 1, new StringValue("nope")), maker.Id, LayerId.Session);

        Assert.True(write.IsError);
        Assert.Equal(ErrorCode.Dormant, write.Error.Code);
    }

    [Fact]
    public void Unknown_fields_on_a_known_schema_are_kept_verbatim()
    {
        var (world, maker, room) = Scene.Build();
        var fields = new Dictionary<int, Value>
        {
            [Scene.Field(world.Schemas.Latest("core.light", 1)!, "range")] = new FloatValue(42),
            [77] = new RawValue("""{"future":[1,2.50,{"a":null}]}"""),
        };

        var light = Scene.Attach(world, room, "core.light", maker.Id, fields: fields);

        Assert.Equal(new RawValue("""{"future":[1,2.50,{"a":null}]}"""), light.Fields.Get(77));
        Assert.Equal(new FloatValue(42), light.Fields.Get(Scene.Field(light.Schema!, "range")));
    }

    [Fact]
    public void World_transforms_compose_up_the_tree()
    {
        var (world, maker, room) = Scene.Build();
        var schema = world.SchemaOf(room.Id)!;
        Scene.Set(world, room.Id, Scene.Field(schema, "position"), new VectorValue(10, 0, 0), maker.Id);
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        Scene.Set(world, lamp.Id, EntitySchema.PositionField, new VectorValue(0, 2, 0), maker.Id);

        var worldPosition = world.WorldTransform(lamp).T;

        Assert.Equal(10, worldPosition.X);
        Assert.Equal(2, worldPosition.Y);
        Assert.Equal(0, worldPosition.Z);
    }

    [Fact]
    public void Removing_an_entity_removes_its_subtree_and_components()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var bulb = Scene.Add(world, lamp.Id, "Bulb", maker.Id);
        var light = Scene.Attach(world, bulb, "core.light", maker.Id);

        var result = world.Commit(new RemoveEntity(lamp.Id), maker.Id, LayerId.Session);

        Assert.True(result.IsOk, result.IsError ? result.Error.ToString() : "ok");
        Assert.Null(world.GetEntity(lamp.Id));
        Assert.Null(world.GetEntity(bulb.Id));
        Assert.Null(world.GetComponent(light.Id));
        Assert.DoesNotContain(lamp.Id, room.Children);
        Assert.Empty(world.ReferencedBy(lamp.Id));
    }

    [Fact]
    public void A_resident_reference_names_a_resident_and_no_element_does()
    {
        var (world, maker, room) = Scene.Build();
        var schema = SchemaJson.Parse("""
            {"name":"test.hinge","major":1,"minor":0,"fields":[
              {"id":1,"name":"lastUser","type":"ref(resident)","relation":{"kind":"link","cardinality":"one","onRemoved":"clear"}},
              {"id":2,"name":"target","type":"ref(entity)","relation":{"kind":"link","cardinality":"one","onRemoved":"clear"}}]}
            """).Value;
        Assert.True(world.Schemas.Register(schema).IsOk);
        var hinge = Scene.Attach(world, room, "test.hinge", maker.Id);
        var lastUser = Scene.Field(schema, "lastUser");
        var target = Scene.Field(schema, "target");

        var written = world.Commit(new SetField(hinge.Id, lastUser, new RefValue(maker.Id.Id)), maker.Id, LayerId.Session);
        var stranger = world.Commit(new SetField(hinge.Id, lastUser, new RefValue(ElementId.New())), maker.Id, LayerId.Session);
        var asEntity = world.Commit(new SetField(hinge.Id, target, new RefValue(maker.Id.Id)), maker.Id, LayerId.Session);

        Assert.True(written.IsOk, written.IsError ? written.Error.ToString() : "ok");
        Assert.Equal(new RefValue(maker.Id.Id), hinge.Fields.Get(lastUser));
        Assert.Equal(ErrorCode.NotFound, stranger.Error.Code);
        Assert.Contains("does not exist", stranger.Error.Message);
        Assert.Equal(ErrorCode.NotFound, asEntity.Error.Code);
    }
}
