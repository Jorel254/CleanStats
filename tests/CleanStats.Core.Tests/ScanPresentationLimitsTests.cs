using CleanStats.Core;
using CleanStats.Core.Model;

namespace CleanStats.Core.Tests;

public class ScanPresentationLimitsTests
{
    private static FileEntry Entry(string path, long size) =>
        new(path, size, DateTime.UtcNow, DateTime.UtcNow);

    [Fact]
    public void SelectForDisplay_ExcludesFilesBelowSizeThreshold()
    {
        var files = new[]
        {
            Entry(@"C:\a\small.txt", ScanPresentationLimits.MinCandidateSizeBytes - 1),
            Entry(@"C:\a\big.bin", ScanPresentationLimits.MinCandidateSizeBytes),
        };

        var displayed = ScanPresentationLimits.SelectForDisplay(files);

        Assert.Single(displayed);
        Assert.Equal(@"C:\a\big.bin", displayed[0].FilePath);
    }

    [Fact]
    public void SelectForDisplay_OrdersBySizeDescending()
    {
        var files = new[]
        {
            Entry(@"C:\a\medium.bin", ScanPresentationLimits.MinCandidateSizeBytes + 10),
            Entry(@"C:\a\huge.bin", ScanPresentationLimits.MinCandidateSizeBytes + 100),
            Entry(@"C:\a\smallish.bin", ScanPresentationLimits.MinCandidateSizeBytes),
        };

        var displayed = ScanPresentationLimits.SelectForDisplay(files);

        Assert.Equal(3, displayed.Count);
        Assert.Equal(@"C:\a\huge.bin", displayed[0].FilePath);
        Assert.Equal(@"C:\a\medium.bin", displayed[1].FilePath);
        Assert.Equal(@"C:\a\smallish.bin", displayed[2].FilePath);
    }

    [Fact]
    public void SelectForDisplay_RespectsMaxDisplayedFiles()
    {
        var files = Enumerable.Range(0, ScanPresentationLimits.MaxDisplayedFiles + 25)
            .Select(i => Entry(
                $@"C:\a\file{i:D5}.bin",
                ScanPresentationLimits.MinCandidateSizeBytes + i))
            .ToArray();

        var displayed = ScanPresentationLimits.SelectForDisplay(files);

        Assert.Equal(ScanPresentationLimits.MaxDisplayedFiles, displayed.Count);
        Assert.Equal(
            ScanPresentationLimits.MinCandidateSizeBytes + ScanPresentationLimits.MaxDisplayedFiles + 24,
            displayed[0].Size);
    }

    [Fact]
    public void SelectForDisplay_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => ScanPresentationLimits.SelectForDisplay(null!));
    }
}
