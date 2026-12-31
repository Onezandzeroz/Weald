using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;

namespace Hearth.Kernel.Model;

/// <summary>
/// The world's policy as data: which agent tiers may enter, how many, and which scopes this world
/// withholds from everyone. A resident's effective scope is the intersection of four upper bounds:
/// role, world policy, trust tier and the consent of anyone perceived.
/// </summary>
public sealed class WorldPolicy
{
    public ISet<TrustTier> AgentTiersAdmitted { get; init; } = new HashSet<TrustTier> { TrustTier.Provisional, TrustTier.Attested, TrustTier.Chartered };

    public int MaxAgents { get; init; } = int.MaxValue;

    /// <summary>Scopes no resident holds in this world, whatever their role. A café may withhold all creation.</summary>
    public ISet<string> WithheldScopes { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public static WorldPolicy Open { get; } = new();

    public static WorldPolicy ReadOnly { get; } = new()
    {
        WithheldScopes = new HashSet<string>([Scopes.CreateDraft, Scopes.CreatePromote, Scopes.CreateShape, Scopes.VariableWrite, Scopes.MemoryWrite, Scopes.BridgeUse], StringComparer.Ordinal),
    };

    /// <summary>Checks a scope for an actor, optionally about a subject resident whose consent matters.</summary>
    public Decision Check(Resident actor, string scope, Resident? subject = null)
    {
        if (actor.IsSystem)
        {
            return Decision.Allow;
        }

        if (actor.IsAgent && !AgentTiersAdmitted.Contains(actor.Tier))
        {
            return Decision.Deny(scope, DenialSource.Policy);
        }

        if (WithheldScopes.Contains(scope))
        {
            return Decision.Deny(scope, DenialSource.Policy);
        }

        // An agent hears about its own standing before its role, because standing is what it can improve.
        if (actor.IsAgent && !Scopes.ForTier(actor.Tier).Contains(scope))
        {
            return Decision.Deny(scope, DenialSource.Tier);
        }

        if (!Scopes.ForRole(actor.Role).Contains(scope) && !actor.ExtraScopes.Contains(scope))
        {
            return Decision.Deny(scope, DenialSource.Role);
        }

        if (subject is not null && !subject.IsSystem && Scopes.PerceptionScopes.Contains(scope) && !subject.Consent.Allows(scope))
        {
            return Decision.Deny(scope, DenialSource.Consent);
        }

        return Decision.Allow;
    }

    /// <summary>
    /// Whether an Ember's need is met in this world. A need names an engine call, which is met unless
    /// the world withholds it, or a scope of the catalogue, which is met when the actor holds it.
    /// </summary>
    public bool Grants(Resident? actor, string need)
    {
        if (WithheldScopes.Contains(need))
        {
            return false;
        }

        return actor is null || !Scopes.All.Contains(need) || Check(actor, need).Allowed;
    }

    /// <summary>Every scope the actor effectively holds, in catalogue order. <c>self.scopes</c> is this list.</summary>
    public IReadOnlyList<string> EffectiveScopes(Resident actor) =>
        Scopes.All.Where(scope => Check(actor, scope).Allowed).ToArray();
}
