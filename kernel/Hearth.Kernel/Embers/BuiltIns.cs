using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;

namespace Hearth.Kernel.Embers;

/// <summary>A built-in of Kindling as the schema pack lists it: what it takes, what it gives, and whether it is a delay primitive.</summary>
public sealed record BuiltInInfo(string Name, IReadOnlyList<(string Name, string Type)> Parameters, string Returns, string Meaning, bool Delay);

/// <summary>
/// The built-ins of Kindling grammar version 1. The kernel emits this catalogue with the schema pack,
/// so Studio, the language server and Forge all read the same list. It is the table of the Kindling
/// specification, and the two change together.
/// </summary>
public static class BuiltIns
{
    /// <summary>The grammar version the catalogue belongs to.</summary>
    public const string GrammarVersion = "1";

    public static IReadOnlyList<BuiltInInfo> All { get; } =
    [
        new("smooth", [("x", "Float or Angle"), ("over", "Duration")], "the type of x",
            "Follows x with a smooth ease: when x changes, the output leaves its present value and reaches the new one after over of virtual time along a cubic ease. A change on the way restarts the ease from the present value.", true),
        new("previous", [("x", "any")], "the type of x", "The value x had at the end of the previous tick; x's initial value on the first tick.", true),
        new("delay", [("x", "any"), ("by", "Duration")], "the type of x", "The value x had by ago, to the nearest tick; x's initial value until then.", true),
        new("sample", [("x", "any")], "the type of x", "The value x has when the reader evaluates, with no dependency: a change in x alone does not re-evaluate the reader.", true),
        new("abs", [("x", "numeric")], "the type of x", "The distance from zero.", false),
        new("floor", [("x", "numeric")], "Int", "The whole number below.", false),
        new("ceil", [("x", "numeric")], "Int", "The whole number above.", false),
        new("round", [("x", "numeric")], "Int", "The nearest whole number, away from zero at the half.", false),
        new("sqrt", [("x", "numeric")], "Float", "The square root. A negative number is a typed error at run time.", false),
        new("min", [("a", "numeric"), ("b", "numeric")], "that type", "The lower of two numbers of one type.", false),
        new("max", [("a", "numeric"), ("b", "numeric")], "that type", "The higher of two numbers of one type.", false),
        new("clamp", [("x", "numeric"), ("low", "that type"), ("high", "that type")], "that type", "x held between low and high.", false),
        new("lerp", [("a", "Float"), ("b", "Float"), ("t", "Float")], "Float", "a moved the fraction t of the way to b.", false),
        new("now", [], "Time", "The session's virtual clock, in seconds.", false),
        new("vec", [("x", "Float"), ("y", "Float"), ("z", "Float")], "Vector", "A vector from its components.", false),
        new("color", [("r", "Float"), ("g", "Float"), ("b", "Float"), ("a", "Float")], "Color", "A colour from its components, each from 0 to 1.", false),
        new("log", [("message", "String")], "nothing", "A line in the host's log and the chronicle.", false),
        new("advance", [("by", "Duration")], "nothing", "In a test's when step only: runs the tick loop for by.", false),
    ];

    /// <summary>The catalogue as the schema pack prints it: the names, then the type catalogue.</summary>
    public static IReadOnlyList<string> TypeNames => TypeCatalog.Names;
}
