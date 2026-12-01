using CleanStats.Core.Contracts;
using CleanStats.Core.Model;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic.FileIO;

namespace CleanStats.Infrastructure;

public sealed class RecycleBinFileCleaner(ILogger<RecycleBinFileCleaner> logger) : IFileCleaner
{
    private readonly ILogger<RecycleBinFileCleaner> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public Task<FileCleanResult> SoftDeleteAsync(
        IReadOnlyList<string> filePaths,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filePaths);

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "El envío a la Papelera de reciclaje solo está disponible en Windows.");
        }

        return Task.Run(() => SoftDeleteCore(filePaths, cancellationToken), cancellationToken);
    }

    private FileCleanResult SoftDeleteCore(
        IReadOnlyList<string> filePaths,
        CancellationToken cancellationToken)
    {
        var results = new List<FileCleanItemResult>(filePaths.Count);

        foreach (string path in filePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(path))
            {
                results.Add(new FileCleanItemResult(
                    "(ruta vacía)",
                    FileCleanItemStatus.Skipped,
                    "La ruta está vacía."));
                continue;
            }

            try
            {
                if (!File.Exists(path))
                {
                    results.Add(new FileCleanItemResult(
                        path,
                        FileCleanItemStatus.Skipped,
                        "El archivo ya no existe."));
                    _logger.LogWarning("Archivo omitido al limpiar (no existe): {FilePath}", path);
                    continue;
                }

                FileSystem.DeleteFile(
                    path,
                    UIOption.OnlyErrorDialogs,
                    RecycleOption.SendToRecycleBin,
                    UICancelOption.DoNothing);

                results.Add(new FileCleanItemResult(path, FileCleanItemStatus.SentToRecycleBin));
                _logger.LogInformation("Archivo enviado a la Papelera: {FilePath}", path);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                results.Add(new FileCleanItemResult(
                    path,
                    FileCleanItemStatus.Failed,
                    ex.Message));
                _logger.LogWarning(
                    ex,
                    "No se pudo enviar a la Papelera: {FilePath}",
                    path);
            }
        }

        return new FileCleanResult(results);
    }
}
