using Gr8B.Engine;

namespace Gr8B.Tests;

public class NumberSequenceFormatTests
{
    private static readonly DateTime Now = new(2027, 3, 9, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("PRJ-{####}", 7, "PRJ-0007")]
    [InlineData("SQ/{yyyy}/{###}", 12, "SQ/2027/012")]
    [InlineData("{yy}{MM}-{#####}", 3, "2703-00003")]
    [InlineData("INV-{yyyyMMdd}-{####}", 1234, "INV-20270309-1234")]
    [InlineData("N{####}", 123456, "N123456")]
    public void Renders_counter_with_width_and_period_tokens(string format, int number, string expected)
        => Assert.Equal(expected, NumberSequenceFormat.Render(format, number, Now));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("PRJ-")]
    [InlineData("PRJ-{##}")]
    [InlineData("PRJ-{####}-{####}")]
    public void Rejects_formats_without_exactly_one_counter(string? format)
        => Assert.Throws<NumberSequenceException>(() => NumberSequenceFormat.Validate(format, false));

    [Fact]
    public void Annual_reset_requires_a_year_in_the_format()
    {
        Assert.Throws<NumberSequenceException>(() => NumberSequenceFormat.Validate("PRJ-{####}", true));
        NumberSequenceFormat.Validate("PRJ-{yyyy}-{####}", true);
        NumberSequenceFormat.Validate("PRJ-{yy}-{####}", true);
        NumberSequenceFormat.Validate("PRJ-{####}", false);
    }
}