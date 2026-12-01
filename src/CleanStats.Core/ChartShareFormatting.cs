namespace CleanStats.Core;

public static class ChartShareFormatting
{
    public static double Percent(long part, long total)
    {
        if (part < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(part));
        }

        if (total < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(total));
        }

        if (total == 0)
        {
            return 0;
        }

        return part * 100.0 / total;
    }

    public static string FormatPercent(long part, long total)
        => $"{Percent(part, total):N0}%";
}
