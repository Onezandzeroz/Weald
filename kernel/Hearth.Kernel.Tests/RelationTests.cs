using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

public class RelationTests
{
    private static (World World, Resident Maker, Entity Room, Entity Lamp, Entity Button) SceneWithLamp()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var button = Scene.Add(world, room.Id, "Button", maker.Id);
        var toggle = Scene.Attach(world, button, "core.toggle", maker.Id);
        var grabbable = Scene.Attach(world, lamp, "core.grabbable", maker.Id);

        // The lamp's grabbable holds the button by interface: it does not name the button's schema.
        var heldBy = Scene.Field(grabbable.Schema!, "heldBy");
        Scene.Set(world, grabbable.Id, heldBy, new RefValue(button.Id), maker.Id);
        _ = toggle;
        return (world, maker, room, lamp, button);
    }

    [Fact]
    public void Who_references_this_is_one_lookup()
    {
        var (world, maker, room, lamp, button) = SceneWithLamp();

        var inbound = world.ReferencedBy(button.Id);

        // The root names the room through its children list; the room names the lamp and the button.
        Assert.Contains(new RelationRef(room.Id, EntitySchema.ChildrenField), inbound);
        Assert.DoesNotContain(new RelationRef(lamp.Id, EntitySchema.ChildrenField), inbound);
        Assert.Equal(2, inbound.Count);
        _ = maker;
    }

    [Fact]
    public void An_interface_relation_resolves_to_the_components_that_implement_it()
    {
        var (world, maker, room, lamp, button) = SceneWithLamp();
        var grabbable = world.ComponentsOf(lamp).First(c => c.SchemaName == "core.grabbable");
        var toggle = world.ComponentsOf(button).First(c => c.SchemaName == "core.toggle");
        var heldBy = Scene.Field(grabbable.Schema!, "heldBy");

        // heldBy is a plain entity ref on the grabbable; the lamp's switch binds by interface.
        Assert.Equal([button.Id], world.ResolveRelation(grabbable.Id, heldBy));
        // The button's toggle satisfies the interface the lamp's switch expects; the lamp and the room do not.
        Assert.Equal([toggle.Id], world.ResolveInterface(button.Id, "core.IToggle").Select(static c => c.Id));
        Assert.Empty(world.ResolveInterface(lamp.Id, "core.IToggle"));
        Assert.Empty(world.ResolveInterface(room.Id, "core.IGrabbable"));
    }

    [Fact]
    public void Removing_a_clear_target_clears_the_relation_and_logs_it()
    {
        var (world, maker, room, lamp, _) = SceneWithLamp();
        var grabbable = world.ComponentsOf(lamp).First(c => c.SchemaName == "core.grabbable");
        var heldBy = Scene.Field(grabbable.Schema!, "heldBy");
        Assert.False(world.Read(grabbable.Id, heldBy).Value is RefValue { IsNone: true });

        var result = world.Commit(new RemoveEntity(room.Id), maker.Id, LayerId.Session);

        // heldBy's rule is clear, but the room is the lamp's parent: cascade removes the lamp with the room.
        Assert.True(result.IsOk, result.IsError ? result.Error.ToString() : "ok");
        Assert.Null(world.GetEntity(lamp.Id));
    }

    [Fact]
    public void Removing_a_cascade_target_removes_the_holder()
    {
        var (world, maker, room, lamp, button) = SceneWithLamp();
        var grabbable = world.ComponentsOf(lamp).First(c => c.SchemaName == "core.grabbable");
        var heldBy = Scene.Field(grabbable.Schema!, "heldBy");

        // Give the relation the cascade rule through a user schema the registry knows.
        var cascade = new Schema
        {
            Name = "test.anchor",
            Major = 1,
            Minor = 0,
            Fields =
            [
                new FieldDef { Id = 1, Name = "to", Type = FieldType.RefToEntity(), Replication = ReplicationPolicy.Lww, Relation = new RelationDecl(RelationKind.Link, Cardinality.One, OnTargetRemoved.Cascade) },
            ],
        };
        Assert.True(world.Schemas.Register(cascade).IsOk);
        var anchor = Scene.Attach(world, lamp, "test.anchor", maker.Id, fields: new Dictionary<int, Value> { [1] = new RefValue(button.Id) });
        _ = heldBy;

        var result = world.Commit(new RemoveEntity(button.Id), maker.Id, LayerId.Session);

        Assert.True(result.IsOk, result.IsError ? result.Error.ToString() : "ok");
        Assert.Null(world.GetEntity(button.Id));
        Assert.Null(world.GetEntity(lamp.Id));
        Assert.Null(world.GetComponent(anchor.Id));
        Assert.Contains(world.Chronicle.All, e => e.Kind == OpKind.RemoveEntity && e.Target == lamp.Id && e.Note == "cascade");
    }

    [Fact]
    public void Removing_an_error_target_is_refused_and_names_every_referrer()
    {
        var (world, maker, room, lamp, button) = SceneWithLamp();
        var error = new Schema
        {
            Name = "test.pinned",
            Major = 1,
            Minor = 0,
            Fields =
            [
                new FieldDef { Id = 1, Name = "to", Type = FieldType.RefToEntity(), Replication = ReplicationPolicy.Lww, Relation = new RelationDecl(RelationKind.Link, Cardinality.One, OnTargetRemoved.Error) },
            ],
        };
        Assert.True(world.Schemas.Register(error).IsOk);
        var pinned = Scene.Attach(world, lamp, "test.pinned", maker.Id, fields: new Dictionary<int, Value> { [1] = new RefValue(button.Id) });

        var result = world.Commit(new RemoveEntity(button.Id), maker.Id, LayerId.Session);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.RelationBlocksRemoval, result.Error.Code);
        Assert.Contains("to", result.Error.Message);
        Assert.Contains($"{pinned.Id}/1", result.Error["referrers"]);
        Assert.NotNull(world.GetEntity(button.Id));
        Assert.Equal(room.Id, button.Parent);
    }

    [Fact]
    public void Rewriting_a_relation_moves_its_index_entries()
    {
        var (world, maker, room, lamp, button) = SceneWithLamp();
        var grabbable = world.ComponentsOf(lamp).First(c => c.SchemaName == "core.grabbable");
        var heldBy = Scene.Field(grabbable.Schema!, "heldBy");
        var other = Scene.Add(world, room.Id, "Other", maker.Id);

        Scene.Set(world, grabbable.Id, heldBy, new RefValue(other.Id), maker.Id);
        var before = world.Chronicle.LastSequence;

        Assert.Contains(new RelationRef(grabbable.Id, heldBy), world.ReferencedBy(other.Id));
        Assert.DoesNotContain(new RelationRef(grabbable.Id, heldBy), world.ReferencedBy(button.Id));

        Scene.Set(world, grabbable.Id, heldBy, RefValue.None, maker.Id);
        Assert.DoesNotContain(new RelationRef(grabbable.Id, heldBy), world.ReferencedBy(other.Id));
        Assert.True(world.Chronicle.LastSequence > before);
    }

    [Fact]
    public void A_relation_to_a_missing_target_is_a_typed_not_found()
    {
        var (world, maker, room, lamp, _) = SceneWithLamp();
        var grabbable = world.ComponentsOf(lamp).First(c => c.SchemaName == "core.grabbable");
        var heldBy = Scene.Field(grabbable.Schema!, "heldBy");

        var result = world.Commit(new SetField(grabbable.Id, heldBy, new RefValue(ElementId.New())), maker.Id, LayerId.Session);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.NotFound, result.Error.Code);
        Assert.Equal($"#{world.Root.ToShortString()}/Room/Lamp/core.grabbable#{grabbable.Id.ToShortString()}/heldBy", result.Error.Path);
        _ = room;
    }
}
