using Hearth.Kernel.Errors;

namespace Hearth.Kernel.Values;

/// <summary>The kinds of value a field can hold. <see cref="Raw"/> marks data a build kept without understanding it.</summary>
public enum FieldKind
{
    Bool,
    Int,
    Float,
    String,
    Enum,
    Color,
    Vector,
    Quaternion,
    Duration,

    /// <summary>An angle in radians, as a door's opening or a wheel's turn. Kindling writes it with <c>deg</c>.</summary>
    Angle,

    Time,
    Asset,
    Ref,
    List,
    Map,
    Set,
    Raw,

    /// <summary>
    /// An ordered sequence that merges as a whole: a write replaces the entire value, where a
    /// <see cref="List"/> takes item changes that concurrent writers both land. Appended after
    /// <see cref="Raw"/> so no kind's number moves.
    /// </summary>
    Array,

    /// <summary>Items keyed by an id the writer mints, so duplicates stay distinct and concurrent adds both land.</summary>
    Bag,
}

/// <summary>What a relation means to tools, agents and the inspector.</summary>
public enum RelationKind
{
    /// <summary>The target is a child entity.</summary>
    Child,

    /// <summary>The target is a component of the holder.</summary>
    Component,

    /// <summary>A plain reference between elements.</summary>
    Link,

    /// <summary>The target is any component implementing a declared interface.</summary>
    Interface,

    /// <summary>The holder belongs to the target, as a lease or an inventory item does.</summary>
    Owner,

    /// <summary>The target is an asset in the content-addressed store.</summary>
    Asset,
}

/// <summary>How many targets a relation may hold.</summary>
public enum Cardinality
{
    One,
    Many,
    Ordered,
}

/// <summary>What happens to a relation when its target is removed. Nothing dangles, ever.</summary>
public enum OnTargetRemoved
{
    /// <summary>The relation becomes none, and the change lands in the chronicle.</summary>
    Clear,

    /// <summary>The holder is removed too, and the removal cascades.</summary>
    Cascade,

    /// <summary>The removal is refused with <see cref="ErrorCode.RelationBlocksRemoval"/> naming every referrer.</summary>
    Error,
}

/// <summary>The four declared properties of a relation.</summary>
public sealed record RelationDecl(RelationKind Kind, Cardinality Cardinality, OnTargetRemoved OnRemoved);

/// <summary>
/// The type of a field, written as text in one canonical form: <c>bool</c>, <c>int</c>, <c>float</c>,
/// <c>string</c>, <c>enum(core.lightKind)</c>, <c>color</c>, <c>vector</c>, <c>quaternion</c>, <c>duration</c>,
/// <c>angle</c>, <c>time</c>, <c>asset(mesh)</c>, <c>ref(entity)</c>, <c>ref(component)</c>,
/// <c>ref(iface:core.IToggle)</c>, <c>ref(resident)</c>, <c>list(T)</c>, <c>map(K, V)</c>, <c>set(T)</c>,
/// <c>array(T)</c>, <c>bag(T)</c>.
/// </summary>
public sealed record FieldType
{
    public const string EntityTarget = "entity";

    public const string ComponentTarget = "component";

    public const string InterfaceTargetPrefix = "iface:";

    /// <summary>A reference to a resident of the session, human or agent, rather than to an element of the world.</summary>
    public const string ResidentTarget = "resident";

    public FieldType()
    {
    }

    public required FieldKind Kind { get; init; }

    /// <summary>The element type of a list or set, or the type an asset or ref names.</summary>
    public FieldType? Element { get; init; }

    /// <summary>The key type of a map.</summary>
    public FieldType? Key { get; init; }

    public string? EnumName { get; init; }

    /// <summary>For refs: <c>entity</c>, <c>component</c>, <c>iface:NAME</c> or <c>resident</c>. For assets: the asset kind.</summary>
    public string? TargetName { get; init; }

    public static FieldType Bool { get; } = new() { Kind = FieldKind.Bool };

    public static FieldType Int { get; } = new() { Kind = FieldKind.Int };

    public static FieldType Float { get; } = new() { Kind = FieldKind.Float };

    public static FieldType String { get; } = new() { Kind = FieldKind.String };

    public static FieldType Color { get; } = new() { Kind = FieldKind.Color };

    public static FieldType Vector { get; } = new() { Kind = FieldKind.Vector };

    public static FieldType Quaternion { get; } = new() { Kind = FieldKind.Quaternion };

    public static FieldType Duration { get; } = new() { Kind = FieldKind.Duration };

    public static FieldType Angle { get; } = new() { Kind = FieldKind.Angle };

    public static FieldType Time { get; } = new() { Kind = FieldKind.Time };

    /// <summary>Data kept without a schema. Valid on values, never on a declared field.</summary>
    public static FieldType Raw { get; } = new() { Kind = FieldKind.Raw };

    public static FieldType EnumOf(string name) => new() { Kind = FieldKind.Enum, EnumName = name };

    public static FieldType AssetOf(string kind) => new() { Kind = FieldKind.Asset, TargetName = kind };

    public static FieldType RefToEntity() => new() { Kind = FieldKind.Ref, TargetName = EntityTarget };

    public static FieldType RefToComponent() => new() { Kind = FieldKind.Ref, TargetName = ComponentTarget };

    public static FieldType RefToInterface(string interfaceName) => new() { Kind = FieldKind.Ref, TargetName = InterfaceTargetPrefix + interfaceName };

    public static FieldType RefToResident() => new() { Kind = FieldKind.Ref, TargetName = ResidentTarget };

    public static FieldType ListOf(FieldType element) => new() { Kind = FieldKind.List, Element = element };

    public static FieldType SetOf(FieldType element) => new() { Kind = FieldKind.Set, Element = element };

    public static FieldType MapOf(FieldType key, FieldType element) => new() { Kind = FieldKind.Map, Key = key, Element = element };

    /// <summary>An ordered sequence that merges as a whole.</summary>
    public static FieldType ArrayOf(FieldType element) => new() { Kind = FieldKind.Array, Element = element };

    /// <summary>Items keyed by an id, so duplicates stay distinct.</summary>
    public static FieldType BagOf(FieldType element) => new() { Kind = FieldKind.Bag, Element = element };

    /// <summary>True for the four collection kinds: list, map, set, array and bag.</summary>
    public bool IsCollection => Kind is FieldKind.List or FieldKind.Map or FieldKind.Set or FieldKind.Array or FieldKind.Bag;

    /// <summary>True for <c>ref</c> and for lists or sets of refs: the fields that carry relations.</summary>
    public bool IsRelation => Kind == FieldKind.Ref || ((Kind is FieldKind.List or FieldKind.Set) && Element is { Kind: FieldKind.Ref });

    /// <summary>The ref type a relation field holds, or null when the field is not a relation.</summary>
    public FieldType? RelationTarget => Kind == FieldKind.Ref ? this : IsRelation ? Element : null;

    /// <summary>
    /// True for a field whose target is a resident rather than an element. Its target is checked against the
    /// session's residents, and it is not indexed with the element relations.
    /// </summary>
    public bool IsResidentRef => Kind == FieldKind.Ref && TargetName == ResidentTarget;

    public string ToCanonicalString() => Kind switch
    {
        FieldKind.Bool => "bool",
        FieldKind.Int => "int",
        FieldKind.Float => "float",
        FieldKind.String => "string",
        FieldKind.Enum => $"enum({EnumName})",
        FieldKind.Color => "color",
        FieldKind.Vector => "vector",
        FieldKind.Quaternion => "quaternion",
        FieldKind.Duration => "duration",
        FieldKind.Angle => "angle",
        FieldKind.Time => "time",
        FieldKind.Asset => $"asset({TargetName})",
        FieldKind.Ref => $"ref({TargetName})",
        FieldKind.List => $"list({Element!.ToCanonicalString()})",
        FieldKind.Set => $"set({Element!.ToCanonicalString()})",
        FieldKind.Map => $"map({Key!.ToCanonicalString()}, {Element!.ToCanonicalString()})",
        FieldKind.Array => $"array({Element!.ToCanonicalString()})",
        FieldKind.Bag => $"bag({Element!.ToCanonicalString()})",
        _ => "raw",
    };

    public override string ToString() => ToCanonicalString();

    public static FieldType Parse(string text) =>
        TryParse(text, out var type, out var error) ? type : throw new FormatException(error);

    public static bool TryParse(string text, out FieldType type, out string error)
    {
        var parser = new TypeParser(text);
        var parsed = parser.Parse();
        if (parsed is null)
        {
            type = null!;
            error = parser.Error ?? "Unknown type error.";
            return false;
        }

        if (!parser.IsAtEnd)
        {
            type = null!;
            error = $"Unexpected text \"{text[parser.Position..]}\" after the type.";
            return false;
        }

        type = parsed;
        error = string.Empty;
        return true;
    }

    /// <summary>Recursive-descent parser for the canonical type text. One instance per text.</summary>
    private sealed class TypeParser
    {
        private readonly string _text;

        private int _position;

        public TypeParser(string text) => _text = text;

        public bool IsAtEnd => _position == _text.Length;

        public int Position => _position;

        public string? Error { get; private set; }

        public static FieldType? ParseInner(string text, out string? error)
        {
            var parser = new TypeParser(text);
            var parsed = parser.Parse();
            if (parsed is not null && !parser.IsAtEnd)
            {
                error = $"Unexpected text \"{text[parser.Position..]}\".";
                return null;
            }

            error = parser.Error;
            return parsed;
        }

        public FieldType? Parse()
        {
            Skip();
            var name = ReadName();
            if (name.Length == 0)
            {
                return Fail($"Expected a type name at position {_position}.");
            }

            Skip();
            if (Peek() == '(')
            {
                _position++;
                var inner = ReadBalanced();
                if (inner is null)
                {
                    return Fail("Unbalanced '(' in type.");
                }

                return name switch
                {
                    "enum" => EnumOf(inner),
                    "asset" => AssetOf(inner),
                    "ref" => ParseRef(inner),
                    "list" => Wrap(inner, ListOf),
                    "set" => Wrap(inner, SetOf),
                    "map" => ParseMap(inner),
                    "array" => Wrap(inner, ArrayOf),
                    "bag" => Wrap(inner, BagOf),
                    _ => Fail($"Unknown compound type \"{name}\"."),
                };
            }

            return name switch
            {
                "bool" => Bool,
                "int" => Int,
                "float" => Float,
                "string" => String,
                "color" => Color,
                "vector" => Vector,
                "quaternion" => Quaternion,
                "duration" => Duration,
                "angle" => Angle,
                "time" => Time,
                "raw" => Raw,
                _ => Fail($"Unknown type \"{name}\"."),
            };
        }

        private FieldType? Wrap(string inner, Func<FieldType, FieldType> wrap)
        {
            var element = ParseInner(inner, out var error);
            return element is null ? Fail(error ?? "Expected an element type.") : wrap(element);
        }

        private FieldType? ParseRef(string target)
        {
            if (target == EntityTarget)
            {
                return RefToEntity();
            }

            if (target == ComponentTarget)
            {
                return RefToComponent();
            }

            if (target == ResidentTarget)
            {
                return RefToResident();
            }

            if (target.StartsWith(InterfaceTargetPrefix, StringComparison.Ordinal) && target.Length > InterfaceTargetPrefix.Length)
            {
                return RefToInterface(target[InterfaceTargetPrefix.Length..]);
            }

            return Fail($"Unknown ref target \"{target}\". Use entity, component, resident or iface:NAME.");
        }

        private FieldType? ParseMap(string inner)
        {
            var comma = FindTopLevelComma(inner);
            if (comma < 0)
            {
                return Fail($"A map type is map(key, value), got \"{inner}\".");
            }

            var key = ParseInner(inner[..comma], out var keyError);
            if (key is null)
            {
                return Fail(keyError ?? "Expected a key type.");
            }

            var element = ParseInner(inner[(comma + 1)..], out var elementError);
            return element is null ? Fail(elementError ?? "Expected a value type.") : MapOf(key, element);
        }

        private FieldType? Fail(string message)
        {
            Error ??= message;
            return null;
        }

        private string ReadName()
        {
            var start = _position;
            while (_position < _text.Length && (char.IsAsciiLetterOrDigit(_text[_position]) || _text[_position] is '_' or '.' or '-' or ':'))
            {
                _position++;
            }

            return _text[start.._position];
        }

        /// <summary>Reads up to the matching ')' and leaves the position after it.</summary>
        private string? ReadBalanced()
        {
            var depth = 1;
            var start = _position;
            while (_position < _text.Length)
            {
                switch (_text[_position])
                {
                    case '(':
                        depth++;
                        break;
                    case ')':
                        depth--;
                        if (depth == 0)
                        {
                            var inner = _text[start.._position];
                            _position++;
                            return inner;
                        }

                        break;
                }

                _position++;
            }

            return null;
        }

        private static int FindTopLevelComma(string text)
        {
            var depth = 0;
            for (var i = 0; i < text.Length; i++)
            {
                switch (text[i])
                {
                    case '(':
                        depth++;
                        break;
                    case ')':
                        depth--;
                        break;
                    case ',' when depth == 0:
                        return i;
                }
            }

            return -1;
        }

        private char Peek() => _position < _text.Length ? _text[_position] : '\0';

        private void Skip()
        {
            while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
            {
                _position++;
            }
        }
    }
}
