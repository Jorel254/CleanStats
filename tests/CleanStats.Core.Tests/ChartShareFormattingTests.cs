using CleanStats.Core;

namespace CleanStats.Core.Tests;

public class ChartShareFormattingTests
{
    [Fact]
    public void Percent_ReturnsShareOfTotal()
    {
        Assert.Equal(25, ChartShareFormatting.Percent(25, 100));
        Assert.Equal(0, ChartShareFormatting.Percent(10, 0));
    }

    [Fact]
    public void FormatPercent_RoundsToWholeNumber()
    {
        Assert.Equal("33%", ChartShareFormatting.FormatPercent(1, 3));
        Assert.Equal("50%", ChartShareFormatting.FormatPercent(1, 2));
    }
}
