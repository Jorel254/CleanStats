namespace CleanStats.Core;

public static class DiskSpaceEstimate
{
    public static long EstimateFreeAfterCleanup(long freeBytes, long selectedBytes, long totalBytes)
    {
        if (freeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(freeBytes));
        }

        if (selectedBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(selectedBytes));
        }

        if (totalBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalBytes));
        }

        long estimated = freeBytes + selectedBytes;
        return estimated > totalBytes ? totalBytes : estimated;
    }
}
