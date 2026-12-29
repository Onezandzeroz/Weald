using Hearth.Kernel.Errors;

namespace Hearth.Kernel.Model;

/// <summary>
/// The named permissions of the platform. A scope names a tool group or an engine call. Every call
/// carries its scopes, and a check runs before anything else.
/// </summary>
public static class Scopes
{
    public const string PerceiveScene = "perceive.scene";

    public const string PerceiveWords = "perceive.words";

    public const string PerceiveVision = "perceive.vision";

    public const string PerceiveVoice = "perceive.voice";

    public const string PerceiveShape = "perceive.shape";

    public const string ActBody = "act.body";

    public const string ActTool = "act.tool";

    public const string InteractUse = "interact.use";

    public const string InteractGrab = "interact.grab";

    public const string InteractMedia = "interact.media";

    public const string UiActivate = "ui.activate";

    public const string CreateDraft = "create.draft";

    public const string CreatePromote = "create.promote";

    public const string CreateShape = "create.shape";

    public const string SocialChat = "social.chat";

    public const string SocialDm = "social.dm";

    public const string SocialRead = "social.read";

    public const string MemoryWrite = "memory.write";

    public const string VariableRead = "variable.read";

    public const string VariableWrite = "variable.write";

    public const string BridgeUse = "bridge.use";

    /// <summary>Every scope the platform names.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        PerceiveScene, PerceiveWords, PerceiveVision, PerceiveVoice, PerceiveShape,
        ActBody, ActTool,
        InteractUse, InteractGrab, InteractMedia, UiActivate,
        CreateDraft, CreatePromote, CreateShape,
        SocialChat, SocialDm, SocialRead,
        MemoryWrite, VariableRead, VariableWrite, BridgeUse,
    ];

    /// <summary>Scopes that concern what a resident lets others perceive about them. Gated by consent at the source.</summary>
    public static readonly IReadOnlyList<string> PerceptionScopes = [PerceiveWords, PerceiveVoice, PerceiveVision, MemoryWrite];

    /// <summary>The upper bound a role sets on its own. World policy, tier and consent can only lower it.</summary>
    public static IReadOnlySet<string> ForRole(Role role) => role switch
    {
        Role.Owner or Role.Keeper or Role.Maker => new HashSet<string>(All, StringComparer.Ordinal),
        Role.Warden => new HashSet<string>([PerceiveScene, PerceiveWords, PerceiveVision, PerceiveVoice, PerceiveShape, ActBody, InteractUse, InteractGrab, InteractMedia, UiActivate, CreateDraft, SocialChat, SocialDm, SocialRead, VariableRead], StringComparer.Ordinal),
        // A draft changes nothing shared, so every visitor may propose. Maker is what adds promotion.
        Role.Visitor => new HashSet<string>([PerceiveScene, PerceiveWords, PerceiveVoice, PerceiveVision, PerceiveShape, ActBody, InteractUse, InteractGrab, InteractMedia, UiActivate, CreateDraft, SocialChat, SocialDm, SocialRead, VariableRead], StringComparer.Ordinal),
        Role.Observer => new HashSet<string>([PerceiveScene, SocialRead], StringComparer.Ordinal),
        _ => new HashSet<string>(StringComparer.Ordinal),
    };

    /// <summary>The upper bound an agent's trust tier sets.</summary>
    public static IReadOnlySet<string> ForTier(TrustTier tier) => tier switch
    {
        TrustTier.Provisional => new HashSet<string>(All.Where(s => s is not (SocialDm or CreatePromote or VariableWrite or BridgeUse)), StringComparer.Ordinal),
        TrustTier.Attested => new HashSet<string>(All.Where(s => s is not VariableWrite), StringComparer.Ordinal),
        _ => new HashSet<string>(All, StringComparer.Ordinal),
    };
}

/// <summary>Which of the four sources refused a scope.</summary>
public enum DenialSource
{
    Role,
    Policy,
    Tier,
    Consent,
}

/// <summary>The outcome of a capability check. A denial always names the refusing source and the missing scope.</summary>
public sealed record Decision
{
    public static Decision Allow { get; } = new(true, null, null);

    private Decision(bool allowed, string? scope, DenialSource? source)
    {
        Allowed = allowed;
        MissingScope = scope;
        Source = source;
    }

    public bool Allowed { get; }

    public string? MissingScope { get; }

    public DenialSource? Source { get; }

    public string Reason => Source switch
    {
        DenialSource.Role => "role",
        DenialSource.Policy => "policy",
        DenialSource.Tier => "tier",
        DenialSource.Consent => "consent",
        _ => string.Empty,
    };

    public static Decision Deny(string scope, DenialSource source) => new(false, scope, source);

    public HearthError ToError(string what) => new(ErrorCode.PermissionDenied, $"{what} needs {MissingScope}. Refused by {Reason}.",
        null, null,
        new Dictionary<string, string> { ["scope"] = MissingScope ?? string.Empty, ["reason"] = Reason });

    public static Decision operator &(Decision left, Decision right) => left.Allowed ? right : left;
}
