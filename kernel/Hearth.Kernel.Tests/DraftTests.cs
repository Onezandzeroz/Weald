using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

public class DraftTests
{
    private static (World World, Resident Maker, Entity Room, Resident Agent) SceneWithAgent()
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("Builder", TrustTier.Attested);
        world.Join(agent);
        return (world, maker, room, agent);
    }

    [Fact]
    public void An_agent_builds_in_a_draft_and_nobody_else_sees_it()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var before = world.EntityCount;

        var receipt = world.Commit(new AddEntity(room.Id, Name: "Draft Desk"), agent.Id, draft.Id).Value;
        var desk = world.GetEntity(receipt.CreatedEntities[0])!;

        Assert.Equal(draft.Id, world.BornIn(desk.Id));
        Assert.Equal(before, world.EntityCount);
        Assert.False(world.View(maker.Id).IsVisible(desk.Id));
        Assert.True(world.View(agent.Id).IsVisible(desk.Id));
        Assert.Contains(desk.Id, world.View(agent.Id).VisibleChildren(room).Select(e => e.Id));
        Assert.DoesNotContain(desk.Id, world.View(maker.Id).VisibleChildren(room).Select(e => e.Id));
        Assert.Equal(draft.Id, world.Chronicle.All[^1].Layer);
    }

    [Fact]
    public void Promotion_makes_the_draft_shared_and_reports_what_landed()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var desk = Scene.Add(world, room.Id, "Draft Desk", agent.Id, draft.Id);
        var toggle = Scene.Attach(world, desk, "core.toggle", agent.Id, draft.Id);
        Scene.Set(world, toggle.Id, Scene.Field(toggle.Schema!, "isOn"), new BoolValue(true), agent.Id, draft.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        Scene.Set(world, room.Id, nameId, new StringValue("Study"), agent.Id, draft.Id);

        var report = world.Promote(agent.Id, maker.Id).Value;

        Assert.True(report.Conflicts.Count == 0, string.Join("; ", report.Conflicts.Select(c => c.Reason)));
        Assert.Equal(LayerId.Session, world.BornIn(desk.Id));
        Assert.Equal(3, world.EntityCount);
        Assert.Equal("Study", room.Name);
        Assert.True(world.View(maker.Id).IsVisible(desk.Id));
        Assert.Empty(draft.Opinions);
        Assert.Contains(world.Chronicle.All, e => e.Kind == OpKind.SetField && e.Target == room.Id && e.FieldId == EntitySchema.ChildrenField && e.Note == $"promoted {desk.Id.ToShortString()} from {agent.Id}'s draft");
        Assert.Contains(desk.Id, room.Children);
        Assert.Contains(report.Accepted, a => a.Contains("Study"));
    }

    [Fact]
    public void A_promotion_lists_conflicts_and_leaves_them_in_the_draft()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        Scene.Set(world, room.Id, nameId, new StringValue("Parlour"), agent.Id, draft.Id);

        Scene.Set(world, room.Id, nameId, new StringValue("Hall"), maker.Id);

        var report = world.Promote(agent.Id, maker.Id).Value;

        Assert.Single(report.Conflicts);
        Assert.Equal(maker.Id, report.Conflicts[0].Other);
        Assert.Equal(0, report.Promoted);
        Assert.Equal("Hall", room.Name);
        Assert.Single(draft.Opinions);
    }

    [Fact]
    public void A_provisional_agent_cannot_promote_even_its_own_draft()
    {
        var (world, _, room, _) = SceneWithAgent();
        var provisional = Resident.Agent("Newbie");
        world.Join(provisional);
        var draft = world.OpenDraft(provisional.Id);
        Scene.Add(world, room.Id, "Thing", provisional.Id, draft.Id);

        var result = world.Promote(provisional.Id, provisional.Id);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.PermissionDenied, result.Error.Code);
        Assert.Equal(Scopes.CreatePromote, result.Error["scope"]);
        Assert.Equal("tier", result.Error["reason"]);
    }

    [Fact]
    public void Undo_pops_the_latest_opinion_and_restores_the_previous_value()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");

        Scene.Set(world, room.Id, nameId, new StringValue("A"), agent.Id, draft.Id);
        Scene.Set(world, room.Id, nameId, new StringValue("B"), agent.Id, draft.Id);
        world.Undo(agent.Id);
        Assert.Equal(new StringValue("A"), world.View(agent.Id).Read(room.Id, nameId).Value);
        world.Undo(agent.Id);
        Assert.Equal(new StringValue("Room"), world.View(agent.Id).Read(room.Id, nameId).Value);
        Assert.Empty(draft.Opinions);
    }

    [Fact]
    public void Undo_removes_a_draft_entity_and_session_undo_restores_a_field()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var desk = Scene.Add(world, room.Id, "Draft Desk", agent.Id, draft.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");

        Scene.Set(world, room.Id, nameId, new StringValue("Study"), agent.Id, draft.Id);
        world.Undo(agent.Id);
        Assert.Equal(new StringValue("Room"), world.View(agent.Id).Read(room.Id, nameId).Value);
        world.Undo(agent.Id);
        Assert.Null(world.GetEntity(desk.Id));

        Scene.Set(world, room.Id, nameId, new StringValue("Studio"), maker.Id);
        var receipt = world.Undo(maker.Id).Value;
        Assert.Equal("Room", room.Name);
        Assert.Contains(world.Chronicle.All, e => e.Batch == receipt.Batch && e.Note == "undo");
    }

    [Fact]
    public void Discarding_a_draft_drops_everything_born_in_it()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var desk = Scene.Add(world, room.Id, "Draft Desk", agent.Id, draft.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        Scene.Set(world, room.Id, nameId, new StringValue("Study"), agent.Id, draft.Id);

        world.DiscardDraft(agent.Id, agent.Id);

        Assert.Null(world.GetEntity(desk.Id));
        Assert.Equal("Room", room.Name);
        Assert.Empty(draft.Opinions);
        Assert.Empty(world.View(agent.Id).DraftSummary());
    }

    [Fact]
    public void A_draft_summary_reads_as_a_diff()
    {
        var (world, _, room, agent) = SceneWithAgent();
        var draft = world.OpenDraft(agent.Id);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");
        Scene.Set(world, room.Id, nameId, new StringValue("Study"), agent.Id, draft.Id);

        var summary = world.View(agent.Id).DraftSummary();

        Assert.Single(summary);
        Assert.Contains("Room/4", summary[0]);
        Assert.Contains("Study", summary[0]);
    }

    [Fact]
    public void A_draft_may_propose_a_removal_without_removing_anything()
    {
        var (world, maker, room, agent) = SceneWithAgent();
        var lamp = Scene.Add(world, room.Id, "Lamp", maker.Id);
        var draft = world.OpenDraft(agent.Id);

        var result = world.Commit(new RemoveEntity(lamp.Id), agent.Id, draft.Id);

        Assert.True(result.IsOk, result.IsError ? result.Error.ToString() : "ok");
        Assert.NotNull(world.GetEntity(lamp.Id));
        Assert.False(world.View(agent.Id).IsVisible(lamp.Id));
        Assert.True(world.View(maker.Id).IsVisible(lamp.Id));

        var report = world.Promote(agent.Id, maker.Id).Value;
        Assert.Empty(report.Conflicts);
        Assert.Null(world.GetEntity(lamp.Id));
    }
}
