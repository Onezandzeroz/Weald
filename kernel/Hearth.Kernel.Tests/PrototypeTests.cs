using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Record = Hearth.Kernel.Persistence.Record;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Presentation;
using Xunit;

namespace Hearth.Kernel.Tests;

/// <summary>
/// Prototypes as data. A Prototype is an entity marked as one; an instance is an entity whose children are a body
/// materialised from it; a resident's edit inside an instance is an override on it; the Prototype's changes reach
/// every tracking instance; and what no override can say is refused at the front door, with nothing left behind.
/// </summary>
public class PrototypeTests
{
    private sealed record Rig(
        World World, Resident Maker, Entity Room, TickLoop Loop, EmberRuntime Embers, PrototypeRuntime Prototypes,
        Entity Crate, Entity Frame, Entity Shelf, Entity Lid, Entity Book, Entity Page);

    /// <summary>
    /// A world with two Prototypes. The Crate has a mesh, a toggle and a socket on its root, a Frame with a Shelf
    /// under it, and a Lid with its own toggle; the Book has a mesh on its root and a Page under it.
    /// </summary>
    private static Rig Build()
    {
        var (world, maker, room) = Scene.Build();
        var loop = new TickLoop(world, new ReactiveGraph());
        var embers = new EmberRuntime(loop);
        var prototypes = new PrototypeRuntime(loop, embers);

        var crate = Scene.Add(world, room.Id, "Crate", maker.Id);
        Scene.Attach(world, crate, MeshSchema.Name, maker.Id, fields: new Dictionary<int, Value> { [MeshSchema.MeshField] = new AssetValue(ContentHash.Of("crate"), "glb") });
        Scene.Attach(world, crate, ToggleSchema.Name, maker.Id);
        Scene.Set(world, crate.Id, EntitySchema.TagsField, new ListValue([new StringValue("wood")]), maker.Id);
        var frame = Scene.Add(world, crate.Id, "Frame", maker.Id);
        Scene.Set(world, frame.Id, EntitySchema.PositionField, new VectorValue(1, 0, 0), maker.Id);
        var shelf = Scene.Add(world, frame.Id, "Shelf", maker.Id);
        Scene.Set(world, shelf.Id, EntitySchema.PositionField, new VectorValue(0, 0.5, 0), maker.Id);
        var lid = Scene.Add(world, crate.Id, "Lid", maker.Id);
        Scene.Set(world, lid.Id, EntitySchema.PositionField, new VectorValue(0, 1, 0), maker.Id);
        Scene.Attach(world, lid, ToggleSchema.Name, maker.Id);

        var book = Scene.Add(world, room.Id, "Book", maker.Id);
        Scene.Attach(world, book, MeshSchema.Name, maker.Id, fields: new Dictionary<int, Value> { [MeshSchema.MeshField] = new AssetValue(ContentHash.Of("book"), "glb") });
        var page = Scene.Add(world, book.Id, "Page", maker.Id);

        Prototypes.Define(world, crate.Id, maker.Id);
        Prototypes.Define(world, book.Id, maker.Id);
        var mark = world.ComponentsOf(crate).Single(component => component.SchemaName == PrototypeSchema.Name);
        Scene.Set(world, mark.Id, PrototypeSchema.SocketsField, new MapValue([new("shelf", new StringValue("Frame/Shelf"))]), maker.Id);

        return new Rig(world, maker, room, loop, embers, prototypes, crate, frame, shelf, lid, book, page);
    }

    private static Entity Place(Rig rig, Entity prototype, VectorValue? at = null) =>
        Prototypes.Instantiate(rig.World, prototype.Id, rig.Room.Id, rig.Maker.Id,
            fields: at is null ? null : new Dictionary<int, Value> { [EntitySchema.PositionField] = at }).Value;

    private static Entity Child(World world, ElementId parent, string name) =>
        Assert.Single(world.Children(world.GetEntity(parent)!), child => child.Name == name);

    private static (double X, double Y, double Z) At(Entity entity)
    {
        var position = Assert.IsType<VectorValue>(entity.Position);
        return (position.X, position.Y, position.Z);
    }

    private static Component Toggle(World world, Entity element) =>
        Assert.Single(element.Components.Select(world.GetComponent).OfType<Component>(), component => component.SchemaName == ToggleSchema.Name);

    private static Component Definition(World world, ElementId instance) =>
        Assert.Single(world.GetEntity(instance)!.Components.Select(world.GetComponent).OfType<Component>(), component => component.SchemaName == InstanceSchema.Name);

    private static string[] Names(World world, ElementId parent) => world.Children(world.GetEntity(parent)!).Select(static child => child.Name).ToArray();

    private static string[] Schemas(World world, ElementId element) =>
        world.GetEntity(element)!.Components.Select(world.GetComponent).OfType<Component>().Select(static component => component.SchemaName).Order().ToArray();

    private static Value Untagged(Override edit, string key) => Override.Untag(Assert.Single(edit.Fields.Entries, pair => pair.Key == key).Value).Value;

    private static void Ticks(Rig rig, int count)
    {
        foreach (var _ in rig.Loop.Run(count))
        {
        }
    }

    // ------------------------------------------------------------------ materialising

    [Fact]
    public void An_instance_is_a_body_materialised_from_its_Prototype()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate, new VectorValue(10, 0, 0));

        // Nothing is written until the settle.
        Assert.Empty(rig.World.Children(instance));
        Assert.Equal(1, rig.Prototypes.Settle());

        var frame = Child(rig.World, instance.Id, "Frame");
        var lid = Child(rig.World, instance.Id, "Lid");
        var shelf = Child(rig.World, frame.Id, "Shelf");

        // Each copy's id comes from the instance and its source, and carries where it came from.
        Assert.Equal(Prototypes.Derived(instance.Id, rig.Frame.Id), frame.Id);
        Assert.Equal(Prototypes.Derived(instance.Id, rig.Shelf.Id), shelf.Id);
        Assert.Equal("Frame", frame.BodyPath);
        Assert.Equal("Frame/Shelf", shelf.BodyPath);
        Assert.Equal("Lid", lid.BodyPath);
        Assert.Equal(instance.Id, frame.InstanceOf);
        Assert.True(frame.IsMaterialised);
        Assert.Equal(At(rig.Frame), At(frame));
        Assert.Equal((0.0, 1.0, 0.0), At(lid));

        // The instance entity takes the Prototype root's place: the root's parts are its own beside its definition, and the mark is not copied.
        Assert.Equal(["core.instance", "core.mesh", "core.toggle"], Schemas(rig.World, instance.Id));
        Assert.Equal(["core.toggle"], Schemas(rig.World, lid.Id));
        Assert.Equal((10.0, 0.0, 0.0), At(instance));

        // The Prototype is untouched.
        Assert.Equal(ElementId.Empty, rig.Frame.InstanceOf);
        Assert.Equal(string.Empty, rig.Frame.BodyPath);
        Assert.Equal("Frame", rig.Frame.Name);
        Assert.True(Prototypes.IsPrototype(rig.World, rig.Crate.Id));
        Assert.True(Prototypes.IsInstance(rig.World, instance.Id));
        Assert.False(Prototypes.IsInstance(rig.World, rig.Crate.Id));
        Assert.False(Prototypes.IsPrototype(rig.World, instance.Id));

        // A settled instance costs nothing more.
        var settled = WorldJson.Hash(rig.World);
        Assert.Equal(0, rig.Prototypes.Settle());
        Assert.Equal(settled, WorldJson.Hash(rig.World));
    }

    [Fact]
    public void A_Prototypes_change_reaches_every_tracking_instance_in_the_tick_it_lands()
    {
        var rig = Build();
        var first = Place(rig, rig.Crate, new VectorValue(10, 0, 0));
        var second = Place(rig, rig.Crate, new VectorValue(20, 0, 0));
        rig.Prototypes.Settle();

        rig.Loop.Post(new SetField(rig.Frame.Id, EntitySchema.PositionField, new VectorValue(2, 0, 0)), rig.Maker.Id, LayerId.Session);
        Assert.Equal((1.0, 0.0, 0.0), At(Child(rig.World, first.Id, "Frame")));
        Ticks(rig, 1);
        Assert.Equal((2.0, 0.0, 0.0), At(Child(rig.World, first.Id, "Frame")));
        Assert.Equal((2.0, 0.0, 0.0), At(Child(rig.World, second.Id, "Frame")));

        // An element the Prototype gains appears in each instance with a copy's id, and one it loses goes.
        var handle = Scene.Add(rig.World, rig.Crate.Id, "Handle", rig.Maker.Id);
        rig.Prototypes.Settle();
        var copy = Child(rig.World, first.Id, "Handle");
        Assert.Equal(Prototypes.Derived(first.Id, handle.Id), copy.Id);
        Assert.Equal("Handle", copy.BodyPath);

        rig.World.Commit(new RemoveEntity(handle.Id), rig.Maker.Id, LayerId.Session);
        rig.Prototypes.Settle();
        Assert.Null(rig.World.GetEntity(copy.Id));
        Assert.Equal(["Frame", "Lid"], Names(rig.World, first.Id));

        // The instance root keeps its own fields: its place is the instance's, not the Prototype's.
        Scene.Set(rig.World, rig.Crate.Id, EntitySchema.PositionField, new VectorValue(99, 0, 0), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((10.0, 0.0, 0.0), At(rig.World.GetEntity(first.Id)!));
        Assert.Equal((20.0, 0.0, 0.0), At(rig.World.GetEntity(second.Id)!));
    }

    // ------------------------------------------------------------------ overrides

    [Fact]
    public void A_residents_edit_inside_an_instance_is_an_override_and_lands_at_once()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var lid = Child(rig.World, instance.Id, "Lid");

        Scene.Set(rig.World, lid.Id, EntitySchema.PositionField, new VectorValue(9, 9, 9), rig.Maker.Id);

        var edit = Assert.Single(Prototypes.Overrides(rig.World, instance.Id));
        Assert.Equal(OverrideSchema.Set, edit.Op);
        Assert.Equal("Lid", edit.Path);
        Assert.Equal(new VectorValue(9, 9, 9), Assert.IsType<VectorValue>(Untagged(edit, "position")));

        // The override is the instance's own component, and the write shows without waiting for a settle.
        Assert.Equal(instance.Id, rig.World.GetComponent(edit.Id)!.Owner);
        Assert.Equal((9.0, 9.0, 9.0), At(lid));
        Assert.Equal((0.0, 1.0, 0.0), At(rig.Lid));

        // The Prototype moves on: the overridden field stays where the override put it.
        Scene.Set(rig.World, rig.Lid.Id, EntitySchema.PositionField, new VectorValue(0, 3, 0), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((9.0, 9.0, 9.0), At(lid));
        Assert.Equal((1.0, 0.0, 0.0), At(Child(rig.World, instance.Id, "Frame")));

        // Withdrawn, the field follows the Prototype again.
        Prototypes.Unset(rig.World, instance.Id, "Lid", "position", rig.Maker.Id);
        Assert.Empty(Prototypes.Overrides(rig.World, instance.Id));
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 3.0, 0.0), At(lid));
    }

    [Fact]
    public void Two_writes_on_one_element_grow_one_override_and_a_components_field_is_keyed_by_its_schema()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var lid = Child(rig.World, instance.Id, "Lid");

        Scene.Set(rig.World, lid.Id, EntitySchema.PositionField, new VectorValue(9, 9, 9), rig.Maker.Id);
        Scene.Set(rig.World, Toggle(rig.World, lid).Id, ToggleSchema.IsOnField, new BoolValue(true), rig.Maker.Id);
        Scene.Set(rig.World, lid.Id, EntitySchema.PositionField, new VectorValue(8, 8, 8), rig.Maker.Id);

        var edit = Assert.Single(Prototypes.Overrides(rig.World, instance.Id));
        Assert.Equal(["position", "toggle.isOn"], edit.Fields.Entries.Select(static pair => pair.Key).Order());
        Assert.Equal(new VectorValue(8, 8, 8), Assert.IsType<VectorValue>(Untagged(edit, "position")));
        Assert.True(Assert.IsType<BoolValue>(Untagged(edit, "toggle.isOn")).Item);

        // The Prototype changes the toggle under it, and the instance keeps its own.
        Scene.Set(rig.World, Toggle(rig.World, rig.Lid).Id, ToggleSchema.IsOnField, new BoolValue(false), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.True(Assert.IsType<BoolValue>(rig.World.FieldsOf(Toggle(rig.World, lid).Id)!.Get(ToggleSchema.IsOnField)).Item);
        Assert.Equal((8.0, 8.0, 8.0), At(lid));
    }

    [Fact]
    public void A_field_the_instances_own_logic_moved_is_kept_until_an_override_says_otherwise()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var frame = Child(rig.World, instance.Id, "Frame");

        // The world's own writes are the instance running: none of them is captured.
        Scene.Set(rig.World, frame.Id, EntitySchema.PositionField, new VectorValue(5, 5, 5), ResidentId.System);
        Assert.Empty(Prototypes.Overrides(rig.World, instance.Id));
        Assert.Equal(0, rig.Prototypes.Settle());

        // The Prototype changes the same field: the instance keeps what its logic wrote.
        Scene.Set(rig.World, rig.Frame.Id, EntitySchema.PositionField, new VectorValue(2, 0, 0), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((5.0, 5.0, 5.0), At(frame));

        // An override says otherwise.
        Prototypes.Set(rig.World, instance.Id, "Frame", rig.Maker.Id, ("position", new VectorValue(7, 7, 7)));
        rig.Prototypes.Settle();
        Assert.Equal((7.0, 7.0, 7.0), At(frame));
    }

    [Fact]
    public void A_removal_and_a_move_are_overrides_and_undone_as_one()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var frame = Child(rig.World, instance.Id, "Frame");
        var lid = Child(rig.World, instance.Id, "Lid");
        var shelf = Child(rig.World, frame.Id, "Shelf");

        var moved = Prototypes.Move(rig.World, instance.Id, "Frame/Shelf", "Lid", -1, rig.Maker.Id).Value.CreatedComponents[0];
        rig.Prototypes.Settle();
        Assert.Equal(lid.Id, rig.World.GetEntity(shelf.Id)!.Parent);
        Assert.Equal("Lid/Shelf", rig.World.GetEntity(shelf.Id)!.BodyPath);

        var removed = Prototypes.Remove(rig.World, instance.Id, "Lid", rig.Maker.Id).Value.CreatedComponents[0];
        rig.Prototypes.Settle();
        Assert.Null(rig.World.GetEntity(lid.Id));
        Assert.Null(rig.World.GetEntity(shelf.Id));
        Assert.Equal(["Frame"], Names(rig.World, instance.Id));

        // The Prototype keeps everything the instance left out.
        Assert.Equal("Lid", rig.Lid.Name);
        Assert.Equal(rig.Frame.Id, rig.Shelf.Parent);

        Prototypes.Undo(rig.World, moved, rig.Maker.Id);
        Prototypes.Undo(rig.World, removed, rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal("Lid", rig.World.GetEntity(lid.Id)!.BodyPath);
        Assert.Equal("Frame/Shelf", rig.World.GetEntity(shelf.Id)!.BodyPath);
        Assert.Equal(frame.Id, rig.World.GetEntity(shelf.Id)!.Parent);
    }

    [Fact]
    public void A_residents_removal_and_reparenting_inside_an_instance_are_captured_as_overrides()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var lid = Child(rig.World, instance.Id, "Lid");
        var frame = Child(rig.World, instance.Id, "Frame");

        Scene.Set(rig.World, lid.Id, EntitySchema.ParentField, new RefValue(frame.Id), rig.Maker.Id);
        var move = Assert.Single(Prototypes.Overrides(rig.World, instance.Id));
        Assert.Equal(OverrideSchema.Move, move.Op);
        Assert.Equal("Lid", move.Path);
        Assert.Equal("Frame", move.Parent);
        Assert.Equal(frame.Id, rig.World.GetEntity(lid.Id)!.Parent);
        rig.Prototypes.Settle();
        Assert.Equal("Frame/Lid", rig.World.GetEntity(lid.Id)!.BodyPath);

        rig.World.Commit(new RemoveEntity(lid.Id), rig.Maker.Id, LayerId.Session);
        var edits = Prototypes.Overrides(rig.World, instance.Id);
        Assert.Equal([OverrideSchema.Move, OverrideSchema.Remove], edits.Select(static edit => edit.Op));
        Assert.Null(rig.World.GetEntity(lid.Id));
        rig.Prototypes.Settle();
        Assert.Equal(["Shelf"], Names(rig.World, frame.Id));
        Assert.Equal("Lid", rig.Lid.Name);
    }

    [Fact]
    public void What_no_override_can_say_is_refused_at_the_front_door_and_nothing_lands()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var lid = Child(rig.World, instance.Id, "Lid");
        var before = WorldJson.Hash(rig.World);

        void Refused(Change change, string advice)
        {
            var refused = rig.World.Commit(change, rig.Maker.Id, LayerId.Session);
            Assert.True(refused.IsError, $"{change} landed.");
            Assert.Equal(ErrorCode.ValidationFailed, refused.Error.Code);
            Assert.Equal("materialised", refused.Error["reason"]);
            Assert.Equal(instance.Id.ToShortString(), refused.Error["instance"]);
            Assert.Contains(advice, refused.Error.Message);
        }

        Refused(new AddEntity(lid.Id, Name: "Nail"), "comes from a Prototype");
        Refused(new AddEntity(instance.Id, Name: "Nail"), "is an instance");
        Refused(new AddComponent(lid.Id, MeshSchema.Name, 1), "comes from a Prototype");
        Refused(new AddComponent(instance.Id, MeshSchema.Name, 1), "is an instance");
        Refused(new RemoveComponent(Toggle(rig.World, lid).Id), "comes from a Prototype");
        Refused(new SetField(lid.Id, EntitySchema.ChildrenField, ListValue.Empty), "comes from a Prototype");
        Refused(new SetField(lid.Id, EntitySchema.InstanceOfField, RefValue.None), "comes from a Prototype");
        Refused(new SetField(lid.Id, EntitySchema.ContextField, MapValue.Empty), "comes from a Prototype");
        Refused(new ProvideContext(lid.Id, "room.light", new FloatValue(1)), "comes from a Prototype");

        Assert.Equal(before, WorldJson.Hash(rig.World));
        Assert.Equal(0, rig.Prototypes.Settle());
    }

    [Fact]
    public void An_override_whose_path_has_left_its_Prototype_is_kept_and_told_once()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var noted = new List<string>();
        rig.Prototypes.Noted += noted.Add;

        Prototypes.Set(rig.World, instance.Id, "Ghost", rig.Maker.Id, ("position", new VectorValue(1, 1, 1)));
        rig.Prototypes.Settle();
        var message = Assert.Single(noted);
        Assert.Contains("Ghost", message);

        // The instance is recomputed again and the same problem is not told twice; the override stays to be undone by hand.
        Prototypes.Set(rig.World, instance.Id, "Frame", rig.Maker.Id, ("position", new VectorValue(2, 2, 2)));
        rig.Prototypes.Settle();
        Assert.Single(noted);
        Assert.Equal(2, Prototypes.Overrides(rig.World, instance.Id).Count);
        Assert.Equal((2.0, 2.0, 2.0), At(Child(rig.World, instance.Id, "Frame")));
    }

    // ------------------------------------------------------------------ sockets, nesting, pinning

    [Fact]
    public void A_socket_takes_another_Prototypes_instance_whose_own_body_the_outer_instance_leaves_alone()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var shelf = Child(rig.World, Child(rig.World, instance.Id, "Frame").Id, "Shelf");

        var added = Prototypes.Insert(rig.World, instance.Id, "shelf", rig.Book.Id, rig.Maker.Id).Value.CreatedComponents[0];
        Assert.Equal(2, rig.Prototypes.Settle());

        var book = Child(rig.World, shelf.Id, "Book");
        Assert.True(Prototypes.IsInstance(rig.World, book.Id));
        Assert.Equal("Frame/Shelf/Book", book.BodyPath);
        Assert.Equal(instance.Id, book.InstanceOf);
        Assert.Equal(rig.Book.Id, Definition(rig.World, book.Id).Get<RefValue>(InstanceSchema.PrototypeField)!.Target);
        var page = Child(rig.World, book.Id, "Page");
        Assert.Equal(book.Id, page.InstanceOf);

        // The outer Prototype changes: the nested instance's elements are that instance's, not the outer one's to remove.
        Scene.Set(rig.World, rig.Frame.Id, EntitySchema.PositionField, new VectorValue(3, 0, 0), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((3.0, 0.0, 0.0), At(Child(rig.World, instance.Id, "Frame")));
        Assert.Equal(Prototypes.Derived(book.Id, rig.Page.Id), page.Id);
        Assert.Equal("Page", rig.World.GetEntity(page.Id)!.Name);

        // Undone, the placed instance goes with its body; the Prototype's own instance is not this world's to touch.
        Prototypes.Undo(rig.World, added, rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Null(rig.World.GetEntity(book.Id));
        Assert.Null(rig.World.GetEntity(page.Id));
        Assert.Empty(rig.World.Children(rig.World.GetEntity(shelf.Id)!));
    }

    [Fact]
    public void A_pinned_instance_stays_on_its_snapshot_until_it_tracks_again()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var frame = Child(rig.World, instance.Id, "Frame");
        var hash = Prototypes.BodyHash(rig.World, rig.Crate.Id).Value;

        Prototypes.Pin(rig.World, instance.Id, rig.Maker.Id);
        var definition = Definition(rig.World, instance.Id);
        Assert.False(definition.Get<BoolValue>(InstanceSchema.TrackingField)!.Item);

        // The snapshot is the body as text, and reads back to what the Prototype was.
        var snapshot = definition.Get<StringValue>(InstanceSchema.SnapshotField)!.Item;
        Assert.Equal(hash, Body.Hash(Body.Parse(snapshot, rig.World.Schemas).Value));

        Scene.Set(rig.World, rig.Frame.Id, EntitySchema.PositionField, new VectorValue(4, 0, 0), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((1.0, 0.0, 0.0), At(frame));

        // A pinned instance still takes its overrides.
        Scene.Set(rig.World, frame.Id, EntitySchema.PositionField, new VectorValue(6, 6, 6), rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((6.0, 6.0, 6.0), At(frame));

        Prototypes.Track(rig.World, instance.Id, rig.Maker.Id);
        Assert.True(Definition(rig.World, instance.Id).Get<BoolValue>(InstanceSchema.TrackingField)!.Item);
        Assert.Equal(string.Empty, Definition(rig.World, instance.Id).Get<StringValue>(InstanceSchema.SnapshotField)!.Item);
        rig.Prototypes.Settle();
        Assert.Equal((6.0, 6.0, 6.0), At(frame));

        // Tracking again, a field without an override follows the Prototype as it stands now.
        Prototypes.Unset(rig.World, instance.Id, "Frame", "position", rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((4.0, 0.0, 0.0), At(frame));
    }

    // ------------------------------------------------------------------ behaviour, saving, identity

    [Fact]
    public void An_Ember_inside_a_Prototype_runs_in_each_instance_on_its_own()
    {
        var rig = Build();
        var compiled = EmberCompiler.Compile("""
            pack hearth.latches

            ember Latch {
              state hits: Int = 0
              event knocked(n: Int)
              on knocked(n) -> hits := hits + n
            }
            """);
        Assert.True(compiled.IsOk, compiled.IsError ? compiled.Error.ToString() : "ok");
        var attached = rig.Embers.Attach(compiled.Value, rig.Crate.Id, rig.Maker.Id);
        Assert.True(attached.IsOk, attached.IsError ? attached.Error.ToString() : "ok");

        var first = Place(rig, rig.Crate);
        var second = Place(rig, rig.Crate);
        rig.Prototypes.Settle();

        var running = rig.Embers.Instances.Select(static instance => instance.Entity).Order().ToArray();
        Assert.Equal(new[] { rig.Crate.Id, first.Id, second.Id }.Order(), running);
        var a = rig.Embers.Instances.Single(instance => instance.Entity == first.Id);
        var b = rig.Embers.Instances.Single(instance => instance.Entity == second.Id);
        var hits = compiled.Value.FieldIds["hits"];

        long Hits(EmberInstance ember) => Assert.IsType<IntValue>(rig.World.FieldsOf(ember.Component)!.Get(hits)).Item;

        rig.Embers.Raise(a.Component, "knocked", [Slot.Of(3L)]);
        Ticks(rig, 1);
        Assert.Equal(3L, Hits(a));
        Assert.Equal(0L, Hits(b));
        Assert.Equal(0L, Hits(rig.Embers.Instances.Single(instance => instance.Entity == rig.Crate.Id)));

        // An Ember's own writes are the instance running, not a resident's edit: none is captured.
        Assert.Empty(Prototypes.Overrides(rig.World, first.Id));
        Assert.Empty(Prototypes.Overrides(rig.World, second.Id));

        // The instance goes, and its Embers with it.
        rig.World.Commit(new RemoveEntity(first.Id), rig.Maker.Id, LayerId.Session);
        Ticks(rig, 1);
        Assert.Equal(2, rig.Embers.Instances.Count);
        Assert.DoesNotContain(rig.Embers.Instances, instance => instance.Entity == first.Id);
    }

    [Fact]
    public void A_saved_world_keeps_its_instances_and_their_overrides_and_loads_back_whole()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        var lid = Child(rig.World, instance.Id, "Lid");
        Scene.Set(rig.World, lid.Id, EntitySchema.PositionField, new VectorValue(9, 9, 9), rig.Maker.Id);

        var record = Record.FromWorld(rig.World, "Crates", rig.Maker.Id);
        var back = record.LoadWorld().Value;

        Assert.Equal(WorldJson.Hash(rig.World), WorldJson.Hash(back));
        Assert.True(Prototypes.IsInstance(back, instance.Id));
        Assert.Equal("Lid", back.GetEntity(lid.Id)!.BodyPath);
        Assert.Equal(instance.Id, back.GetEntity(lid.Id)!.InstanceOf);
        Assert.Equal((9.0, 9.0, 9.0), At(back.GetEntity(lid.Id)!));
        var edit = Assert.Single(Prototypes.Overrides(back, instance.Id));
        Assert.Equal("Lid", edit.Path);

        // A runtime on the loaded world has nothing to do until the Prototype changes under an instance.
        var loop = new TickLoop(back, new ReactiveGraph());
        var prototypes = new PrototypeRuntime(loop);
        var settled = WorldJson.Hash(back);
        Assert.Equal(0, prototypes.Settle());
        Assert.Equal(settled, WorldJson.Hash(back));
    }

    [Fact]
    public void Derived_ids_are_the_same_for_the_same_instance_and_source_and_a_bodys_hash_is_what_it_reads()
    {
        var a = ElementId.New();
        var b = ElementId.New();
        var c = ElementId.New();
        Assert.Equal(Derivation.Of(a, b), Derivation.Of(a, b));
        Assert.NotEqual(Derivation.Of(a, b), Derivation.Of(a, c));
        Assert.NotEqual(Derivation.Of(a, b), Derivation.Of(b, a));
        Assert.NotEqual(Derivation.Of(a, b), Derivation.Part(b));
        Assert.Equal(Derivation.Part(b), Derivation.Part(b));

        var rig = Build();
        var hash = Prototypes.BodyHash(rig.World, rig.Crate.Id).Value;
        Assert.Equal(hash, Prototypes.BodyHash(rig.World, rig.Crate.Id).Value);

        // The text a snapshot keeps reads back to the same body.
        var body = Prototypes.ReadBody(rig.World, rig.Crate.Id).Value;
        Body.Repath(body);
        Assert.Equal(hash, Body.Hash(Body.Parse(Body.Write(body), rig.World.Schemas).Value));
        Assert.Equal(["Frame", "Lid"], body.Children.Select(static child => child.Name).ToArray());

        // A repeated name among siblings is told apart by six characters of its source.
        Scene.Set(rig.World, rig.Lid.Id, EntitySchema.NameField, new StringValue("Frame"), rig.Maker.Id);
        var renamed = Prototypes.ReadBody(rig.World, rig.Crate.Id).Value;
        Body.Repath(renamed);
        Assert.Equal("Frame#" + rig.Lid.Id.ToString()[^6..], renamed.Children[1].Path);
        Assert.NotEqual(hash, Body.Hash(renamed));
    }

    [Fact]
    public void A_move_override_puts_an_element_where_it_says_among_its_siblings()
    {
        var rig = Build();
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        Assert.Equal(["Frame", "Lid"], Names(rig.World, instance.Id));

        Prototypes.Move(rig.World, instance.Id, "Lid", "", 0, rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal(["Lid", "Frame"], Names(rig.World, instance.Id));
        Assert.Equal("Lid", Child(rig.World, instance.Id, "Lid").BodyPath);
        Assert.Equal((0.0, 1.0, 0.0), At(Child(rig.World, instance.Id, "Lid")));
        Assert.Equal(0, rig.Prototypes.Settle());
    }

    // ------------------------------------------------------------------ variants

    /// <summary>The Crate with two themes: warm lifts the Lid to two, cool to four, and warm is the default.</summary>
    private static (Entity Warm, Entity Cool) Themes(Rig rig)
    {
        var warm = Prototypes.Offer(rig.World, rig.Crate.Id, "theme", "warm", rig.Maker.Id).Value;
        var cool = Prototypes.Offer(rig.World, rig.Crate.Id, "theme", "cool", rig.Maker.Id).Value;
        Prototypes.Set(rig.World, warm.Id, "Lid", rig.Maker.Id, ("position", new VectorValue(0, 2, 0)));
        Prototypes.Set(rig.World, cool.Id, "Lid", rig.Maker.Id, ("position", new VectorValue(0, 4, 0)));
        Prototypes.Default(rig.World, rig.Crate.Id, "theme", "warm", rig.Maker.Id);
        return (warm, cool);
    }

    [Fact]
    public void A_variant_is_a_layer_of_opinions_over_the_base_and_an_instances_own_override_wins()
    {
        var rig = Build();
        Themes(rig);
        Assert.Equal(["warm", "cool"], Prototypes.Offered(rig.World, rig.Crate.Id).Select(static variant => variant.Name));
        Assert.Equal(("theme", "warm"), Variants.Of(rig.World, Prototypes.Offered(rig.World, rig.Crate.Id)[0].Id));
        Assert.Equal(new Dictionary<string, string> { ["theme"] = "warm" }, Variants.Defaults(rig.World, rig.Crate.Id));

        var plain = Place(rig, rig.Crate);
        var edited = Place(rig, rig.Crate);
        rig.Prototypes.Settle();

        // The default theme reaches an instance that chooses none, and is no part of the body or of the Prototype.
        Assert.Equal((0.0, 2.0, 0.0), At(Child(rig.World, plain.Id, "Lid")));
        Assert.Equal(["Frame", "Lid"], Names(rig.World, plain.Id));
        Assert.Equal((0.0, 1.0, 0.0), At(rig.Lid));

        // The instance's own override of the same field wins.
        Prototypes.Set(rig.World, edited.Id, "Lid", rig.Maker.Id, ("position", new VectorValue(7, 7, 7)));
        rig.Prototypes.Settle();
        Assert.Equal((7.0, 7.0, 7.0), At(Child(rig.World, edited.Id, "Lid")));
        Assert.Equal((0.0, 2.0, 0.0), At(Child(rig.World, plain.Id, "Lid")));

        // Withdrawn, the field returns to the variant's value: that is the base the instance was given.
        Prototypes.Unset(rig.World, edited.Id, "Lid", "position", rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 2.0, 0.0), At(Child(rig.World, edited.Id, "Lid")));
    }

    [Fact]
    public void A_change_to_a_variant_reaches_the_instances_taking_it_and_a_choice_no_longer_offered_takes_the_default()
    {
        var rig = Build();
        var (warm, cool) = Themes(rig);
        var plain = Place(rig, rig.Crate);
        var chosen = Place(rig, rig.Crate);
        rig.Prototypes.Settle();

        Prototypes.Choose(rig.World, chosen.Id, "theme", "cool", rig.Maker.Id);
        Assert.Equal(new Dictionary<string, string> { ["theme"] = "cool" }, Variants.Chosen(rig.World, chosen.Id));
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 2.0, 0.0), At(Child(rig.World, plain.Id, "Lid")));
        Assert.Equal((0.0, 4.0, 0.0), At(Child(rig.World, chosen.Id, "Lid")));

        // The warm theme moves, and only the instance taking it does.
        Prototypes.Set(rig.World, warm.Id, "Lid", rig.Maker.Id, ("position", new VectorValue(0, 3, 0)));
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 3.0, 0.0), At(Child(rig.World, plain.Id, "Lid")));
        Assert.Equal((0.0, 4.0, 0.0), At(Child(rig.World, chosen.Id, "Lid")));

        // The Prototype stops offering cool: the instance that chose it takes the default.
        rig.World.Commit(new RemoveEntity(cool.Id), rig.Maker.Id, LayerId.Session);
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 3.0, 0.0), At(Child(rig.World, chosen.Id, "Lid")));
        Assert.Equal(new Dictionary<string, string> { ["theme"] = "cool" }, Variants.Chosen(rig.World, chosen.Id));

        // A group left to the default by hand reads the same.
        Prototypes.Unchoose(rig.World, chosen.Id, "theme", rig.Maker.Id);
        Assert.Empty(Variants.Chosen(rig.World, chosen.Id));
        Assert.Equal(0, rig.Prototypes.Settle());
    }

    [Fact]
    public void A_pinned_instance_stays_on_the_base_with_its_variants()
    {
        var rig = Build();
        var (_, cool) = Themes(rig);
        var instance = Place(rig, rig.Crate);
        rig.Prototypes.Settle();
        Prototypes.Choose(rig.World, instance.Id, "theme", "cool", rig.Maker.Id);
        rig.Prototypes.Settle();
        var lid = Child(rig.World, instance.Id, "Lid");
        Assert.Equal((0.0, 4.0, 0.0), At(lid));

        Prototypes.Pin(rig.World, instance.Id, rig.Maker.Id);
        Prototypes.Set(rig.World, cool.Id, "Lid", rig.Maker.Id, ("position", new VectorValue(0, 5, 0)));
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 4.0, 0.0), At(lid));

        Prototypes.Track(rig.World, instance.Id, rig.Maker.Id);
        rig.Prototypes.Settle();
        Assert.Equal((0.0, 5.0, 0.0), At(lid));
    }

    [Fact]
    public void A_variant_is_offered_once_per_group_and_name()
    {
        var rig = Build();
        var (warm, _) = Themes(rig);

        var again = Prototypes.Offer(rig.World, rig.Crate.Id, "theme", "warm", rig.Maker.Id);
        Assert.True(again.IsError);
        Assert.Equal(ErrorCode.Conflict, again.Error.Code);
        Assert.Equal("warm", again.Error["name"]);
        Assert.Equal(2, Prototypes.Offered(rig.World, rig.Crate.Id).Count);

        // Its name is not a name an entity may have: the entity goes unnamed, and the variant keeps its name.
        var deep = Prototypes.Offer(rig.World, rig.Crate.Id, "theme", "deep-blue", rig.Maker.Id).Value;
        Assert.Equal(string.Empty, deep.Name);
        Assert.Equal(("theme", "deep-blue"), Variants.Of(rig.World, deep.Id));
        Assert.True(Prototypes.IsVariant(rig.World, deep.Id));
        Assert.Equal("warm", warm.Name);
    }

    // ------------------------------------------------------------------ the front door, widened for bodies

    [Fact]
    public void A_set_may_build_on_what_an_earlier_change_of_it_creates()
    {
        var (world, maker, room) = Scene.Build();
        var id = ElementId.New();

        var built = world.Commit(ChangeSet.Of(
            new AddEntity(room.Id, Name: "Lamp", Id: id),
            new AddComponent(id, MeshSchema.Name, 1),
            new AddEntity(id, Name: "Shade"),
            new SetField(id, EntitySchema.PositionField, new VectorValue(1, 2, 3))), maker.Id, LayerId.Session);

        Assert.True(built.IsOk, built.IsError ? built.Error.ToString() : "ok");
        var lamp = world.GetEntity(id)!;
        Assert.Equal(["core.mesh"], Schemas(world, id));
        Assert.Equal("Shade", Assert.Single(world.Children(lamp)).Name);
        Assert.Equal((1.0, 2.0, 3.0), At(lamp));
    }

    [Fact]
    public void A_set_may_not_do_more_to_what_an_earlier_change_of_it_removes()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var before = WorldJson.Hash(world);

        var refused = world.Commit(ChangeSet.Of(
            new RemoveEntity(lamp.Id),
            new SetField(lamp.Id, EntitySchema.PositionField, new VectorValue(1, 2, 3))), maker.Id, LayerId.Session);

        Assert.True(refused.IsError);
        Assert.Equal(ErrorCode.NotFound, refused.Error.Code);
        Assert.Contains("removed earlier", refused.Error.Message);
        Assert.NotNull(world.GetEntity(lamp.Id));
        Assert.Equal(before, WorldJson.Hash(world));
    }

    [Fact]
    public void Only_the_system_reorders_the_trees_lists_and_only_as_the_same_members()
    {
        var (world, maker, room) = Scene.Build();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var table = Scene.Add(world, room.Id, "Table", maker.Id);
        var order = new ListValue([new RefValue(table.Id), new RefValue(lamp.Id)]);

        // A resident does not write the list: an entity is added or removed instead.
        var refused = world.Commit(new SetField(room.Id, EntitySchema.ChildrenField, order), maker.Id, LayerId.Session);
        Assert.True(refused.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, refused.Error.Code);
        Assert.Contains("structural", refused.Error.Message);

        // The system does, as the same members in another order.
        var reordered = world.Commit(new SetField(room.Id, EntitySchema.ChildrenField, order), ResidentId.System, LayerId.Session);
        Assert.True(reordered.IsOk, reordered.IsError ? reordered.Error.ToString() : "ok");
        Assert.Equal([table.Id, lamp.Id], world.GetEntity(room.Id)!.Children);

        // Another set of members is not an order.
        var stool = Scene.Add(world, room.Id, "Stool", maker.Id);
        var notMembers = world.Commit(new SetField(room.Id, EntitySchema.ChildrenField, new ListValue([new RefValue(stool.Id)])), ResidentId.System, LayerId.Session);
        Assert.True(notMembers.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, notMembers.Error.Code);
        Assert.Equal([table.Id, lamp.Id, stool.Id], world.GetEntity(room.Id)!.Children);
    }
}
