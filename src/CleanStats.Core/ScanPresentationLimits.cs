using CleanStats.Core.Model;

namespace CleanStats.Core;

public static class ScanPresentationLimits
{
    // docs/scope.md — umbral inicial de presentación de candidatos.
    public const long MinCandidateSizeBytes = 10_485_760;

    // Tope de filas materializadas en la grilla (acota memoria de UI).
    public const int MaxDisplayedFiles = 5_000;

    public static IReadOnlyList<FileEntry> SelectForDisplay(IEnumerable<FileEntry> fileEntries)
    {
        ArgumentNullException.ThrowIfNull(fileEntries);

        return fileEntries
            .Where(entry => entry.Size >= MinCandidateSizeBytes)
            .OrderByDescending(entry => entry.Size)
            .ThenBy(entry => entry.FilePath, StringComparer.OrdinalIgnoreCase)
            .Take(MaxDisplayedFiles)
            .ToList();
    }
}
