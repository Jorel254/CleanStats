using CleanStats.Core;
using CleanStats.Core.Model;

namespace CleanStats.Core.Tests;

public class CleanEligibilityTests
{
    [Theory]
    [InlineData(ClassificationCategory.Temporary, ClassificationStatus.Classified, true)]
    [InlineData(ClassificationCategory.Cache, ClassificationStatus.Classified, true)]
    [InlineData(ClassificationCategory.Log, ClassificationStatus.Classified, true)]
    [InlineData(ClassificationCategory.Dump, ClassificationStatus.Classified, true)]
    [InlineData(ClassificationCategory.Other, ClassificationStatus.Classified, false)]
    [InlineData(ClassificationCategory.Temporary, ClassificationStatus.PendingReview, false)]
    [InlineData(ClassificationCategory.Cache, ClassificationStatus.Unclassified, false)]
    [InlineData(ClassificationCategory.Log, ClassificationStatus.PendingReview, false)]
    public void IsCleanable_RespectsCategoryAndStatus(
        ClassificationCategory category,
        ClassificationStatus status,
        bool expected)
    {
        Assert.Equal(expected, CleanEligibility.IsCleanable(category, status));
    }

    [Fact]
    public void IsCleanable_FileScanRow_UsesCategoryAndStatus()
    {
        var row = new FileScanRow(
            "temp.tmp",
            @"C:\temp\temp.tmp",
            ClassificationCategory.Temporary,
            ClassificationStatus.Classified,
            1024,
            "1KB",
            "Clasificado",
            "Temporal",
            ".tmp");

        Assert.True(CleanEligibility.IsCleanable(row));
        Assert.True(row.CanClean);
    }
}
