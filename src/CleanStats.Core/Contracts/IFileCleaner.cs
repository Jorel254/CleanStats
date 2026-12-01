using CleanStats.Core.Model;

namespace CleanStats.Core.Contracts;

public interface IFileCleaner
{
    Task<FileCleanResult> SoftDeleteAsync(
        IReadOnlyList<string> filePaths,
        CancellationToken cancellationToken);
}
