namespace CleanStats.Core.Model;

public enum FileCleanItemStatus
{
    SentToRecycleBin,
    Skipped,
    Failed
}

public sealed class FileCleanItemResult
{
    public string FilePath { get; }
    public FileCleanItemStatus Status { get; }
    public string? ErrorMessage { get; }

    public FileCleanItemResult(string filePath, FileCleanItemStatus status, string? errorMessage = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("La ruta del archivo es obligatoria.", nameof(filePath));
        }

        if (!Enum.IsDefined(typeof(FileCleanItemStatus), status))
        {
            throw new ArgumentException("El estado de limpieza no es válido.", nameof(status));
        }

        FilePath = filePath;
        Status = status;
        ErrorMessage = errorMessage;
    }
}

public sealed class FileCleanResult
{
    public IReadOnlyList<FileCleanItemResult> Items { get; }
    public int SentToRecycleBinCount { get; }
    public int FailedCount { get; }
    public int SkippedCount { get; }

    public FileCleanResult(IEnumerable<FileCleanItemResult> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        Items = items.ToArray();
        SentToRecycleBinCount = Items.Count(i => i.Status == FileCleanItemStatus.SentToRecycleBin);
        FailedCount = Items.Count(i => i.Status == FileCleanItemStatus.Failed);
        SkippedCount = Items.Count(i => i.Status == FileCleanItemStatus.Skipped);
    }
}
