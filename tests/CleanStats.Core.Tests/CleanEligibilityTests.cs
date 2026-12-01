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
    public void IsPreferredJunk_OnlyClassifiedCleanupCategories(
        ClassificationCategory category,
        ClassificationStatus status,
        bool expected)
    {
        Assert.Equal(expected, CleanEligibility.IsPreferredJunk(category, status));
    }

    [Fact]
    public void IsCleanable_AllowsManuallySelectedOtherRows()
    {
        var other = new FileScanRow(
            "doc.pdf",
            @"C:\docs\doc.pdf",
            ClassificationCategory.Other,
            ClassificationStatus.PendingReview,
            2048,
            "2KB",
            "Pendiente de revisión",
            "Otro",
            ".pdf");

        Assert.False(CleanEligibility.IsPreferredJunk(other));
        Assert.True(CleanEligibility.IsCleanable(other));
        Assert.True(other.CanClean);
    }

    [Fact]
    public void IsPreferredJunk_FileScanRow_UsesCategoryAndStatus()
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

        Assert.True(CleanEligibility.IsPreferredJunk(row));
        Assert.True(row.IsPreferredJunk);
        Assert.True(row.CanClean);
    }
}
