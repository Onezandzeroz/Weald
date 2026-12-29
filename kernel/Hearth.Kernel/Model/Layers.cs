using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;

namespace Hearth.Kernel.Model;

/// <summary>Which kind of layer an opinion lives in. Stronger layers win: a draft over the session, the session over the base.</summary>
public enum LayerKind
{
    /// <summary>The saved world as loaded. Nobody writes it during a session.</summary>
    Base,

    /// <summary>Shared live edits by every resident with build rights.</summary>
    Session,

    /// <summary>Proposals owned by one resident. Others may preview them as a ghost overlay.</summary>
    Draft,
}

/// <summary>Identifies a layer. Zero is the base, one is the session, and two and up are drafts keyed by their owner.</summary>
public readonly record struct LayerId(int Value) : IComparable<LayerId>
{
    public static readonly LayerId Base = new(0);

    public static readonly LayerId Session = new(1);

    public bool IsBase => Value == Base.Value;

    public bool IsSession => Value == Session.Value;

    public bool IsDraft => Value >= 2;

    public LayerKind Kind => IsBase ? LayerKind.Base : IsSession ? LayerKind.Session : LayerKind.Draft;

    public int CompareTo(LayerId other) => Value.CompareTo(other.Value);

    public override string ToString() => IsBase ? "base" : IsSession ? "session" : $"draft:{Value}";
}

/// <summary>An account holder. Every resident has a kind: human, agent or service. Residents are entities too, in the full model.</summary>
public readonly record struct ResidentId(ElementId Id) : IComparable<ResidentId>
{
    /// <summary>The kernel itself, for changes no resident asked for such as a relation clearing after a removal.</summary>
    public static readonly ResidentId System = new(ElementId.Empty);

    public static ResidentId New() => new(ElementId.New());

    public static ResidentId Parse(string text) => new(ElementId.Parse(text));

    public bool IsSystem => Id.IsEmpty;

    public int CompareTo(ResidentId other) => Id.CompareTo(other.Id);

    public override string ToString() => IsSystem ? "system" : Id.ToString();
}
