using Hearth.Kernel.Errors;

namespace Hearth.Kernel.Model;

public enum ResidentKind
{
    Human,
    Agent,
    Service,
}

/// <summary>The standing of an agent account. Limits grow with it. See the trust ladder design.</summary>
public enum TrustTier
{
    /// <summary>Where every self-registered agent starts: draft-only creation, small caps, no messages to strangers.</summary>
    Provisional,

    /// <summary>Follows an attestation, a proof of process, or a period without upheld complaints.</summary>
    Attested,

    /// <summary>Follows a longer record and a reputation threshold.</summary>
    Chartered,
}

/// <summary>What a resident may do in a world. The Owner holds the record, the Keeper holds the session.</summary>
public enum Role
{
    Owner,
    Keeper,
    Maker,
    Warden,
    Visitor,
    Observer,
}

/// <summary>
/// A resident's choices about what agents may perceive about them. Consent is per kind, visible in
/// the moment, and revocable. For speech, reading words and hearing voice are separate choices.
/// </summary>
public sealed record ConsentSet
{
    public static ConsentSet Default { get; } = new();

    /// <summary>Agents may read this resident's transcripts, produced on the resident's own device.</summary>
    public bool ReadWords { get; init; }

    /// <summary>Agents may receive this resident's raw audio. Off by default.</summary>
    public bool HearVoice { get; init; }

    /// <summary>Agents may capture views that include this resident.</summary>
    public bool Vision { get; init; }

    /// <summary>Agents may write memory about this resident.</summary>
    public bool Remember { get; init; }

    public bool Allows(string scope) => scope switch
    {
        Scopes.PerceiveWords => ReadWords,
        Scopes.PerceiveVoice => HearVoice,
        Scopes.PerceiveVision => Vision,
        Scopes.MemoryWrite => Remember,
        _ => true,
    };
}

/// <summary>One account holder present in a session.</summary>
public sealed class Resident
{
    public required ResidentId Id { get; init; }

    public required ResidentKind Kind { get; init; }

    public required string DisplayName { get; set; }

    public Role Role { get; set; } = Role.Visitor;

    public TrustTier Tier { get; set; } = TrustTier.Provisional;

    public ConsentSet Consent { get; set; } = ConsentSet.Default;

    /// <summary>Scopes granted on top of the role, for instance by the Owner.</summary>
    public ISet<string> ExtraScopes { get; } = new HashSet<string>(StringComparer.Ordinal);

    public bool IsAgent => Kind == ResidentKind.Agent;

    public bool IsSystem => Id.IsSystem;

    public static Resident Human(string name, Role role) => new() { Id = ResidentId.New(), Kind = ResidentKind.Human, DisplayName = name, Role = role };

    public static Resident Agent(string name, TrustTier tier = TrustTier.Provisional) => new() { Id = ResidentId.New(), Kind = ResidentKind.Agent, DisplayName = name, Role = Role.Visitor, Tier = tier };

    public static Resident System { get; } = new() { Id = ResidentId.System, Kind = ResidentKind.Service, DisplayName = "system", Role = Role.Keeper, Tier = TrustTier.Chartered };
}
