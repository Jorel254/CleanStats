using CleanStats.Core.Model;
using CleanStats.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace CleanStats.Infrastructure.Tests;

public class RecycleBinFileCleanerTests
{
    [Fact]
    public async Task SoftDeleteAsync_ExistingFile_SendsToRecycleBin()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        string path = Path.Combine(
            Path.GetTempPath(),
            $"CleanStats-clean-{Guid.NewGuid():N}.tmp");

        await File.WriteAllTextAsync(path, "clean-me");

        try
        {
            var cleaner = new RecycleBinFileCleaner(
                NullLogger<RecycleBinFileCleaner>.Instance);

            FileCleanResult result = await cleaner.SoftDeleteAsync(
                [path],
                CancellationToken.None);

            Assert.Equal(1, result.SentToRecycleBinCount);
            Assert.Equal(0, result.FailedCount);
            Assert.False(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task SoftDeleteAsync_MissingFile_IsSkipped()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        string path = Path.Combine(
            Path.GetTempPath(),
            $"CleanStats-missing-{Guid.NewGuid():N}.tmp");

        var cleaner = new RecycleBinFileCleaner(
            NullLogger<RecycleBinFileCleaner>.Instance);

        FileCleanResult result = await cleaner.SoftDeleteAsync(
            [path],
            CancellationToken.None);

        Assert.Equal(1, result.SkippedCount);
        Assert.Equal(0, result.SentToRecycleBinCount);
        Assert.Equal(FileCleanItemStatus.Skipped, result.Items[0].Status);
    }
}
