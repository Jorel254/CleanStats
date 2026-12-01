using CleanStats.Core;
using CleanStats.Core.Model;

namespace CleanStats.Core.Tests;

public class FileScanRowFilterTests
{
    private static FileScanRow Row(
        string name,
        string path,
        string category,
        string status) =>
        new(
            name,
            path,
            ClassificationCategory.Temporary,
            ClassificationStatus.Classified,
            1024,
            "1KB",
            status,
            category,
            ".tmp");

    [Fact]
    public void Matches_SearchByName_IsCaseInsensitive()
    {
        var row = Row("Cache.tmp", @"C:\Temp\Cache.tmp", "Temporal", "Clasificado");

        Assert.True(FileScanRowFilter.Matches(row, "cache", null, null));
        Assert.False(FileScanRowFilter.Matches(row, "nope", null, null));
    }

    [Fact]
    public void Matches_SearchByPath()
    {
        var row = Row("a.tmp", @"C:\Users\Demo\AppData\Local\Temp\a.tmp", "Temporal", "Clasificado");

        Assert.True(FileScanRowFilter.Matches(row, "appdata", null, null));
    }

    [Fact]
    public void Matches_CategoryAndStatusFilters()
    {
        var row = Row("log.etl", @"C:\logs\log.etl", "Log", "Clasificado");

        Assert.True(FileScanRowFilter.Matches(
            row, null, "Log", "Clasificado"));
        Assert.False(FileScanRowFilter.Matches(
            row, null, "Cache", "Clasificado"));
        Assert.False(FileScanRowFilter.Matches(
            row, null, "Log", "Pendiente de revisión"));
        Assert.True(FileScanRowFilter.Matches(
            row, null, FileScanRowFilter.AllCategoriesLabel, FileScanRowFilter.AllStatusesLabel));
    }
}
