using Hearth.Kernel.Errors;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

/// <summary>
/// Charter commitment 9: every action is accountable. A mutation made through the front door by an
/// agent leaves a chronicle entry that names the agent, the layer and the batch. This is the audit
/// trail an appeal reads, so it is tested as a property over every kind of change an agent can make.
/// </summary>
public class AccountabilityTests
{
    [Fact]
    public void Every_agent_mutation_is_in_the_chronicle_and_names_the_agent()
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("scout", TrustTier.Provisional);
        world.Join(agent);
        var draft = world.OpenDraft(agent.Id);
        var before = world.Chronicle.LastSequence;

        var entity = Scene.Add(world, room.Id, "Scout note", agent.Id, draft.Id);
        var toggle = Scene.Attach(world, entity, "core.toggle", agent.Id, draft.Id);
        Scene.Set(world, entity.Id, EntitySchema.NameField, new StringValue("renamed"), agent.Id, draft.Id);
        world.Commit(new RemoveComponent(toggle.Id), agent.Id, draft.Id);
        world.Commit(new RemoveEntity(entity.Id), agent.Id, draft.Id);

        var events = world.Chronicle.Since(before).ToList();
        Assert.Equal(5, events.Count);
        Assert.All(events, e => Assert.Equal(agent.Id, e.Actor));
        Assert.All(events, e => Assert.Equal(draft.Id, e.Layer));
        Assert.Contains(events, static e => e.Kind == OpKind.AddEntity);
        Assert.Contains(events, static e => e.Kind == OpKind.AddComponent);
        Assert.Contains(events, static e => e.Kind == OpKind.SetField);
        Assert.Contains(events, static e => e.Kind == OpKind.RemoveComponent);
        Assert.Contains(events, static e => e.Kind == OpKind.RemoveEntity);
    }

    [Fact]
    public void A_promotion_keeps_the_author_and_names_the_maker_who_approved_it()
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("scout", TrustTier.Provisional);
        world.Join(agent);
        var draft = world.OpenDraft(agent.Id);
        var note = Scene.Add(world, room.Id, "Scout note", agent.Id, draft.Id);
        Scene.Set(world, note.Id, EntitySchema.PositionField, new VectorValue(1, 1, 1), agent.Id, draft.Id);
        var drafted = world.Chronicle.LastSequence;

        var report = world.Promote(agent.Id, maker.Id);
        Assert.True(report.IsOk, report.IsError ? report.Error!.ToString() : "ok");

        // The author stays the author: the draft events keep the agent's name, in the draft layer.
        var authored = world.Chronicle.Since(0).Where(e => e.Layer == draft.Id).ToList();
        Assert.Equal(2, authored.Count);
        Assert.All(authored, e => Assert.Equal(agent.Id, e.Actor));

        // The promotion is the maker's act, and names whose draft it was.
        var promotion = world.Chronicle.Since(drafted).ToList();
        Assert.NotEmpty(promotion);
        Assert.All(promotion, e => Assert.Equal(maker.Id, e.Actor));
        Assert.Contains(promotion, e => e.Note is not null && e.Note.Contains(agent.Id.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public void A_refused_action_leaves_no_trace_in_the_world()
    {
        var (world, maker, room) = Scene.Build();
        var agent = Resident.Agent("scout", TrustTier.Provisional);
        world.Join(agent);
        var hash = WorldJson.Hash(world);
        var before = world.Chronicle.LastSequence;

        // A Listener agent has no promote scope: the shared world is closed to it.
        var refused = world.Commit(new SetField(room.Id, EntitySchema.NameField, new StringValue("hijacked")), agent.Id, LayerId.Session);

        Assert.True(refused.IsError);
        Assert.Equal(ErrorCode.PermissionDenied, refused.Error.Code);
        Assert.Equal(hash, WorldJson.Hash(world));
        Assert.Equal(before, world.Chronicle.LastSequence);
    }

    [Fact]
    public void A_corrupt_component_header_is_a_typed_error_not_an_exception()
    {
        // Found by the decoder fuzz: a component without "schema" or "major" used to escape the
        // loader as a KeyNotFoundException.
        const string missing = """
            {"format":0,"entities":[{"id":"00000000000000000000000000000001","fields":{"1":null}}],"components":[{"id":"00000000000000000000000000000002","owner":"00000000000000000000000000000001"}]}
            """;
        var result = WorldJson.Parse(missing);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.FormatError, result.Error!.Code);
        // Paths name the element by its short form, as every other loader error does.
        Assert.EndsWith("/schema", result.Error.Path);

        var notNumber = WorldJson.Parse(missing.Replace("\"owner\":", "\"schema\":\"core.mesh\",\"major\":\"one\",\"owner\":", StringComparison.Ordinal));
        Assert.True(notNumber.IsError);
        Assert.EndsWith("/major", notNumber.Error!.Path);
    }
}
