using Hearth.Kernel.Errors;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Model;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

public class PermissionTests
{
    [Fact]
    public void A_visitor_cannot_write_the_session_but_can_open_a_draft()
    {
        var (world, maker, room) = Scene.Build();
        var visitor = Resident.Human("Theo", Role.Visitor);
        world.Join(visitor);
        var nameId = Scene.Field(world.SchemaOf(room.Id)!, "name");

        var sessionWrite = world.Commit(new SetField(room.Id, nameId, new StringValue("Nope")), visitor.Id, LayerId.Session);

        Assert.True(sessionWrite.IsError);
        Assert.Equal(ErrorCode.PermissionDenied, sessionWrite.Error.Code);
        Assert.Equal(Scopes.CreatePromote, sessionWrite.Error["scope"]);
        Assert.Equal("role", sessionWrite.Error["reason"]);

        var draft = world.OpenDraft(visitor.Id);
        var draftWrite = world.Commit(new SetField(room.Id, nameId, new StringValue("Maybe")), visitor.Id, draft.Id);

        Assert.True(draftWrite.IsOk, draftWrite.IsError ? draftWrite.Error.ToString() : "ok");
        Assert.Equal("Room", room.Name);
        Assert.Equal(new StringValue("Maybe"), world.View(visitor.Id).Read(room.Id, nameId).Value);
        Assert.Equal(new StringValue("Room"), world.View(maker.Id).Read(room.Id, nameId).Value);
    }

    [Fact]
    public void A_draft_belongs_to_its_owner()
    {
        var (world, maker, room) = Scene.Build();
        var other = Resident.Human("Ana", Role.Visitor);
        world.Join(other);
        var draft = world.OpenDraft(other.Id);

        var result = world.Commit(new AddEntity(room.Id, Name: "Sneaky"), maker.Id, draft.Id);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.PermissionDenied, result.Error.Code);
    }

    [Fact]
    public void An_observer_reads_but_cannot_chat_or_touch()
    {
        var (world, _, _) = Scene.Build();
        var observer = Resident.Human("Eve", Role.Observer);
        world.Join(observer);

        Assert.True(world.Can(observer.Id, Scopes.PerceiveScene).Allowed);
        Assert.True(world.Can(observer.Id, Scopes.SocialRead).Allowed);
        var chat = world.Can(observer.Id, Scopes.SocialChat);
        Assert.False(chat.Allowed);
        Assert.Equal(DenialSource.Role, chat.Source);
    }

    [Fact]
    public void A_provisional_agent_is_bounded_by_its_tier()
    {
        var (world, _, _) = Scene.Build();
        var agent = Resident.Agent("Scout", TrustTier.Provisional);
        world.Join(agent);

        var dm = world.Can(agent.Id, Scopes.SocialDm);
        Assert.False(dm.Allowed);
        Assert.Equal(DenialSource.Tier, dm.Source);
        Assert.False(world.Can(agent.Id, Scopes.CreatePromote).Allowed);
        Assert.True(world.Can(agent.Id, Scopes.CreateDraft).Allowed);

        var attested = Resident.Agent("Guide", TrustTier.Attested);
        world.Join(attested);
        Assert.True(world.Can(attested.Id, Scopes.SocialDm).Allowed);
    }

    [Fact]
    public void Perception_scopes_yield_to_the_subjects_consent()
    {
        var (world, _, _) = Scene.Build();
        var agent = Resident.Agent("Listener", TrustTier.Attested);
        world.Join(agent);
        var human = Resident.Human("Quiet", Role.Visitor);
        world.Join(human);

        var words = world.Can(agent.Id, Scopes.PerceiveWords, human);
        Assert.False(words.Allowed);
        Assert.Equal(DenialSource.Consent, words.Source);

        var voice = world.Can(agent.Id, Scopes.PerceiveVoice, human);
        Assert.False(voice.Allowed);
        Assert.Equal(DenialSource.Consent, voice.Source);

        human.Consent = human.Consent with { ReadWords = true };
        Assert.True(world.Can(agent.Id, Scopes.PerceiveWords, human).Allowed);
        Assert.False(world.Can(agent.Id, Scopes.PerceiveVoice, human).Allowed);
    }

    [Fact]
    public void A_world_policy_can_withhold_scopes_from_everyone_and_refuse_agent_tiers()
    {
        var policy = new WorldPolicy
        {
            WithheldScopes = new HashSet<string> { Scopes.CreateDraft, Scopes.CreatePromote },
            AgentTiersAdmitted = new HashSet<TrustTier> { TrustTier.Attested },
        };
        var world = World.Create(policy: policy);
        var owner = Resident.Human("Mira", Role.Owner);
        world.Join(owner);
        var provisional = Resident.Agent("Newbie");
        var refused = world.Join(provisional);

        var denied = world.Can(owner.Id, Scopes.CreateDraft);
        Assert.False(denied.Allowed);
        Assert.Equal(DenialSource.Policy, denied.Source);
        Assert.True(refused.IsError);
        Assert.Equal("policy", refused.Error["reason"]);
        Assert.Single(world.Residents);
    }

    [Fact]
    public void Effective_scopes_list_is_the_intersection_in_catalogue_order()
    {
        var (world, _, _) = Scene.Build();
        var agent = Resident.Agent("Scout");
        world.Join(agent);

        var scopes = world.Policy.EffectiveScopes(agent);

        Assert.DoesNotContain(Scopes.SocialDm, scopes);
        Assert.DoesNotContain(Scopes.CreatePromote, scopes);
        Assert.Contains(Scopes.CreateDraft, scopes);
        var catalogue = Scopes.All.ToList();
        Assert.Equal(scopes.OrderBy(catalogue.IndexOf).ToList(), scopes);
    }

    [Fact]
    public void A_resident_who_has_not_joined_cannot_commit()
    {
        var (world, _, room) = Scene.Build();
        var ghost = Resident.Human("Ghost", Role.Maker);

        var result = world.Commit(new SetField(room.Id, EntitySchema.NameField, new StringValue("boo")), ghost.Id, LayerId.Session);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.NotFound, result.Error.Code);
    }
}
