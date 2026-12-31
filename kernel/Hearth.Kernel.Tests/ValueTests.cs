using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Tests;

public class ValueTests
{
    [Fact]
    public void Typed_and_tagged_forms_round_trip()
    {
        foreach (var (value, type) in Examples())
        {
            var typed = ValueJson.Parse(value.ToJson(type), type);
            var tagged = ValueJson.Parse(value.ToJson(), null);

            Assert.True(typed.IsOk, $"{value.ToJson()} typed: {Describe(typed)}");
            Assert.True(tagged.IsOk, $"{value.ToJson()} tagged: {Describe(tagged)}");
            Assert.Equal(value, typed.Value);
            Assert.Equal(value, tagged.Value);
        }

        static string Describe<T>(Result<T> result) => result.IsOk ? "ok" : result.Error.ToString();
    }

    [Fact]
    public void Negative_zero_prints_as_zero()
    {
        Assert.Equal("[0,0,1]", new VectorValue(-0.0, 0.0, 1).ToJson(FieldType.Vector));
        Assert.Equal("0", new FloatValue(-0.0).ToJson(FieldType.Float));
    }

    [Fact]
    public void Floats_print_in_shortest_round_trip_form()
    {
        Assert.Equal("0.1", new FloatValue(0.1).ToJson(FieldType.Float));
        Assert.Equal("1E+300", new FloatValue(1e300).ToJson(FieldType.Float));
        Assert.Equal("1", new FloatValue(1.0).ToJson(FieldType.Float));
        Assert.Equal("\"NaN\"", new FloatValue(double.NaN).ToJson(FieldType.Float));
        Assert.Equal("\"-Infinity\"", new FloatValue(double.NegativeInfinity).ToJson(FieldType.Float));
    }

    [Fact]
    public void Maps_and_sets_are_order_independent()
    {
        var a = new MapValue(new Dictionary<string, Value> { ["b"] = new IntValue(2), ["a"] = new IntValue(1) });
        var b = new MapValue(new Dictionary<string, Value> { ["a"] = new IntValue(1), ["b"] = new IntValue(2) });
        var s1 = new SetValue([new IntValue(2), new IntValue(1)]);
        var s2 = new SetValue([new IntValue(1), new IntValue(2)]);
        var l1 = new ListValue([new IntValue(2), new IntValue(1)]);

        Assert.Equal(a, b);
        Assert.Equal(a.ToJson(), b.ToJson());
        Assert.Equal(s1, s2);
        Assert.NotEqual(l1, new ListValue([new IntValue(1), new IntValue(2)]));
    }

    [Fact]
    public void Validation_names_the_exact_failing_element()
    {
        var type = FieldType.ListOf(FieldType.Vector);
        var value = new ListValue([new VectorValue(0, 0, 0), new StringValue("oops")]);

        var result = ValueChecks.Validate(type, value, "Room/Lamp/points");

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.ValidationFailed, result.Error.Code);
        Assert.Equal("Room/Lamp/points[1]", result.Error.Path);
        Assert.Equal("vector", result.Error["expected"]);
        Assert.Equal("""{"kind":"string","value":"oops"}""", result.Error["actual"]);
    }

    [Fact]
    public void Field_types_round_trip_through_their_canonical_text()
    {
        string[] texts =
        [
            "bool", "int", "float", "string", "enum(core.lightKind)", "color", "vector", "quaternion", "duration", "angle", "time",
            "asset(mesh)", "ref(entity)", "ref(component)", "ref(iface:core.IToggle)", "ref(resident)", "list(float)", "map(string, list(ref(entity)))", "set(int)",
        ];

        foreach (var text in texts)
        {
            Assert.True(FieldType.TryParse(text, out var type, out var error), error);
            Assert.Equal(text, type.ToCanonicalString());
        }
    }

    [Fact]
    public void A_bad_field_type_is_rejected_with_a_reason()
    {
        Assert.False(FieldType.TryParse("list(", out _, out var error));
        Assert.Contains("Unbalanced", error);
        Assert.False(FieldType.TryParse("ref(banana)", out _, out error));
        Assert.Contains("ref target", error);
        Assert.False(FieldType.TryParse("int float", out _, out error));
        Assert.Contains("Unexpected text", error);
    }

    [Fact]
    public void An_angle_keeps_radians_and_reports_degrees()
    {
        var angle = new AngleValue(Math.PI / 2);

        Assert.Equal(90.0, angle.Degrees, 9);
        Assert.Equal("1.5707963267948966", angle.ToJson(FieldType.Angle));
        Assert.Equal("""{"kind":"angle","value":1.5707963267948966}""", angle.ToJson());
        Assert.Equal("90 deg", angle.ToString());
        Assert.Equal(angle, ValueChecks.Validate(FieldType.Angle, angle, "Door/openAngle").Value);
        Assert.True(ValueChecks.Validate(FieldType.Angle, new AngleValue(double.NaN), "Door/openAngle").IsError);
        Assert.True(ValueChecks.Validate(FieldType.Angle, new FloatValue(1), "Door/openAngle").IsError);
    }

    private static IEnumerable<(Value Value, FieldType Type)> Examples()
    {
        yield return (new BoolValue(true), FieldType.Bool);
        yield return (new IntValue(-42), FieldType.Int);
        yield return (new FloatValue(1.25), FieldType.Float);
        yield return (new StringValue("hi \"there\" \\ <>& é 日本"), FieldType.String);
        yield return (new EnumValue("Point"), FieldType.EnumOf("core.lightKind"));
        yield return (new ColorValue(0.5, 0.25, 1, 0), FieldType.Color);
        yield return (new VectorValue(1, -2, 3.5), FieldType.Vector);
        yield return (QuaternionValue.Identity, FieldType.Quaternion);
        yield return (new DurationValue(0.6), FieldType.Duration);
        yield return (new AngleValue(95.0 * Math.PI / 180.0), FieldType.Angle);
        yield return (new TimeValue(12.5), FieldType.Time);
        yield return (new AssetValue(ContentHash.Of("mesh"), "glb"), FieldType.AssetOf("mesh"));
        yield return (RefValue.None, FieldType.RefToEntity());
        yield return (new RefValue(ElementId.New()), FieldType.RefToComponent());
        yield return (new RefValue(ElementId.New()), FieldType.RefToResident());
        yield return (new ListValue([new IntValue(1), new IntValue(2)]), FieldType.ListOf(FieldType.Int));
        yield return (new MapValue(new Dictionary<string, Value> { ["x"] = new FloatValue(1) }), FieldType.MapOf(FieldType.String, FieldType.Float));
        yield return (new SetValue([new RefValue(ElementId.New())]), FieldType.SetOf(FieldType.RefToEntity()));
        yield return (new RawValue("""{"weird":[1,2.50,{"a":null}]}"""), new FieldType { Kind = FieldKind.Raw });
    }
}
