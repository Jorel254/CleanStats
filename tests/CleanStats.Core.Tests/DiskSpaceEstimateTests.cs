using CleanStats.Core;

namespace CleanStats.Core.Tests;

public class DiskSpaceEstimateTests
{
    [Fact]
    public void EstimateFreeAfterCleanup_AddsSelectionToFreeSpace()
    {
        long free = 67L * 1024 * 1024 * 1024;
        long selected = 22L * 1024 * 1024 * 1024;
        long total = 120L * 1024 * 1024 * 1024;

        long after = DiskSpaceEstimate.EstimateFreeAfterCleanup(free, selected, total);

        Assert.Equal(free + selected, after);
    }

    [Fact]
    public void EstimateFreeAfterCleanup_CapsAtTotalCapacity()
    {
        long after = DiskSpaceEstimate.EstimateFreeAfterCleanup(
            freeBytes: 100,
            selectedBytes: 50,
            totalBytes: 120);

        Assert.Equal(120, after);
    }
}
