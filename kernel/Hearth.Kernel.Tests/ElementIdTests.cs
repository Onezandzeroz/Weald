using Hearth.Kernel.Ids;

namespace Hearth.Kernel.Tests;

public class ElementIdTests
{
    [Fact]
    public void Text_form_is_32_lowercase_hex_and_round_trips()
    {
        var id = ElementId.New();

        var text = id.ToString();

        Assert.Equal(32, text.Length);
        Assert.Matches("^[0-9a-f]{32}$", text);
        Assert.Equal(id, ElementId.Parse(text));
        Assert.Equal(id, ElementId.FromBytes(id.ToBytes()));
    }

    [Fact]
    public void Ids_from_one_process_are_strictly_increasing()
    {
        var ids = new List<ElementId>();
        for (var i = 0; i < 10_000; i++)
        {
            ids.Add(ElementId.New());
        }

        for (var i = 1; i < ids.Count; i++)
        {
            Assert.True(ids[i - 1] < ids[i], $"id {i} did not increase: {ids[i - 1]} then {ids[i]}");
        }
    }

    [Fact]
    public void Ids_order_by_their_timestamp()
    {
        var older = ElementId.FromTimestamp(1_000, 12345);
        var newer = ElementId.FromTimestamp(2_000, 12345);

        Assert.True(older < newer);
        Assert.Equal(1_000, older.TimestampMillis);
        Assert.Equal(2_000, newer.TimestampMillis);
        Assert.True(ElementId.FromTimestamp(2_000, 12345, randomHigh16: 1) > newer);
        Assert.True(ElementId.FromTimestamp(2_000, 12346) > newer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("00000000000000000000000000000000g")]
    [InlineData("0000000000000000000000000000000")]
    [InlineData("0000000000000000000000000000000000")]
    public async Task Malformed_text_is_rejected(string text)
    {
        Assert.False(ElementId.TryParse(text, out _));
    }

    [Fact]
    public void Same_millisecond_mints_do_not_collide()
    {
        var set = new HashSet<ElementId>();
        for (var i = 0; i < 50_000; i++)
        {
            Assert.True(set.Add(ElementId.New()));
        }
    }
}
