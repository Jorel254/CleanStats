using CleanStats.Core;
using CleanStats.Core.Contracts;
using CleanStats.Core.Model;
using CleanStats.Core.Progress;
using System.IO;
using Microsoft.Extensions.Logging;
namespace CleanStats.Infrastructure
{
    public class FileScanner : IFileScanner
    {
        private readonly IFileClassifier _fileClassifier;
        private readonly ILogger<FileScanner> _logger;
        public FileScanner(IFileClassifier classifier, ILogger<FileScanner> logger)
        {
            _fileClassifier = classifier ?? throw new ArgumentNullException(nameof(classifier));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        public Task<ScanResult> ScanAsync(ScanOptions options, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Iniciando escaneo de archivos en: {RootPath}", options.RootPath);
            if (options == null)
            {
                _logger.LogError("Se proporcionaron opciones de escaneo nulas.");
                throw new ArgumentNullException(nameof(options));
            }
            if (cancellationToken.IsCancellationRequested)
            {
                ScanResult result = new ScanResult([], [], [], ScanStatus.Cancelled);
                _logger.LogInformation("Escaneo cancelado antes de iniciar. Estado: {ScanStatus}", result.Status);
                return Task.FromResult(result);
            }
            return Task.Run(() =>
            {
                ScanResult result = ScanCore(options, progress, cancellationToken);

                _logger.LogInformation(
                    "Escaneo finalizado. Estado: {ScanStatus}",
                    result.Status);

                return result;
            });
        }
        private ScanResult ScanCore(ScanOptions options, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
        {
            Queue<string> directoriesToScan = new Queue<string>();
            directoriesToScan.Enqueue(options.RootPath);
            List<FileEntry> fileEntries = new List<FileEntry>();
            List<ScanIssue> issues = new List<ScanIssue>();
            List<ClassificationResult> classificationResults = new List<ClassificationResult>();
            while (directoriesToScan.Count > 0)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return new ScanResult(fileEntries.ToArray(), issues.ToArray(), classificationResults.ToArray(), ScanStatus.Cancelled);
                }
                string nextDirectory = directoriesToScan.Dequeue();
                try
                {
                    foreach (string subDirectory in Directory.EnumerateDirectories(nextDirectory))
                    {
                        try
                        {
                            DirectoryInfo dirInfo = new DirectoryInfo(subDirectory);

                            // docs/risks.md: no seguir puntos de reanálisis (junctions/symlinks) por defecto.
                            if (dirInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
                            {
                                continue;
                            }

                            if (!options.IncludeHiddenFiles &&
                                dirInfo.Attributes.HasFlag(FileAttributes.Hidden))
                            {
                                continue;
                            }
                        }
                        catch (UnauthorizedAccessException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                                null,
                                subDirectory,
                                ScanIssueError.DirectoryError,
                                $"No se pudieron obtener los datos del directorio: {subDirectory}",
                                ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new DirectoryFailedProgress(issue));
                            _logger.LogWarning("No se pudieron obtener los datos del directorio: {Directory}. Error: {Error}", subDirectory, ex.ToString());
                            continue;
                        }
                        catch (IOException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                                null,
                                subDirectory,
                                ScanIssueError.DirectoryError,
                                $"No se pudieron obtener los datos del directorio: {subDirectory}",
                                ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new DirectoryFailedProgress(issue));
                            _logger.LogWarning("No se pudieron obtener los datos del directorio: {Directory}. Error: {Error}", subDirectory, ex.ToString());
                            continue;
                        }

                        if (IsExcludedPath(subDirectory, options.ExcludedPaths))
                        {
                            continue;
                        }
                        directoriesToScan.Enqueue(subDirectory);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    ScanIssue issue = new ScanIssue(
                        null,
                        nextDirectory,
                        ScanIssueError.DirectoryError,
                        $"No se pudieron enumerar los subdirectorios de: {nextDirectory}",
                        ex.ToString());
                    issues.Add(issue);
                    progress?.Report(new DirectoryFailedProgress(issue));
                    _logger.LogWarning("No se pudieron enumerar los subdirectorios de: {Directory}. Error: {Error}", nextDirectory, ex.ToString());
                }
                catch (IOException ex)
                {
                    ScanIssue issue = new ScanIssue(
                        null,
                        nextDirectory,
                        ScanIssueError.DirectoryError,
                        $"No se pudieron enumerar los subdirectorios: {nextDirectory}",
                        ex.ToString());
                    issues.Add(issue);
                    progress?.Report(new DirectoryFailedProgress(issue));
                    _logger.LogWarning("No se pudieron enumerar los subdirectorios de: {Directory}. Error: {Error}", nextDirectory, ex.ToString());
                }
                try
                {
                    foreach (string filePath in Directory.EnumerateFiles(nextDirectory))
                    {
                        // Por ahora, solo identificar el archivo.
                        if (cancellationToken.IsCancellationRequested)
                        {
                            return new ScanResult(
                                fileEntries.ToArray(),
                                issues.ToArray(),
                                classificationResults.ToArray(),
                                ScanStatus.Cancelled);
                        }
                        FileEntry entry;
                        try
                        {
                            progress?.Report(new FileDiscoveredProgress(filePath));
                            FileInfo fileInfo = new FileInfo(filePath);

                            if (!options.IncludeHiddenFiles &&
                                fileInfo.Attributes.HasFlag(FileAttributes.Hidden))
                            {
                                continue;
                            }

                            entry = new FileEntry(
                                filePath,
                                fileInfo.Length,
                                fileInfo.LastWriteTimeUtc,
                                fileInfo.CreationTimeUtc);
                        }
                        catch (UnauthorizedAccessException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                                filePath,
                                null,
                                ScanIssueError.FileError,
                                $"No se pudieron obtener los datos del archivo: {filePath}",
                                ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new FileFailedProgress(issue));
                            _logger.LogWarning("No se pudieron obtener los datos del archivo: {FilePath}. Error: {Error}", filePath, ex.ToString());
                            continue;
                        }
                        catch (IOException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                                filePath,
                                null,
                                ScanIssueError.FileError,
                                $"No se pudieron obtener los datos del archivo: {filePath}",
                                ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new FileFailedProgress(issue));
                            _logger.LogWarning("No se pudieron obtener los datos del archivo: {FilePath}. Error: {Error}", filePath, ex.ToString());
                            continue;
                        }

                        try
                        {
                            var classificationResult = _fileClassifier.ClassifyFile(entry);
                            classificationResults.Add(classificationResult);
                            fileEntries.Add(entry);

                            progress?.Report(
                                new FileProcessedProgress(entry, classificationResult));
                        }
                        catch (UnauthorizedAccessException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                                filePath,
                                null,
                                ScanIssueError.FileError,
                                $"No se pudieron clasificar los datos del archivo: {filePath}",
                                ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new FileFailedProgress(issue));
                            _logger.LogWarning("No se pudieron clasificar los datos del archivo: {FilePath}. Error: {Error}", filePath, ex.ToString());
                            continue;
                        }
                        catch (IOException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                                filePath,
                                null,
                                ScanIssueError.FileError,
                                $"No se pudieron clasificar los datos del archivo: {filePath}",
                                ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new FileFailedProgress(issue));
                            _logger.LogWarning("No se pudieron clasificar los datos del archivo: {FilePath}. Error: {Error}", filePath, ex.ToString());
                            continue;
                        }
                        catch (InvalidOperationException ex)
                        {
                            ScanIssue issue = new ScanIssue(
                            filePath,
                            null,
                            ScanIssueError.FileError,
                            $"Error durante la clasificación del archivo: {filePath}",
                            ex.ToString());
                            issues.Add(issue);
                            progress?.Report(new FileFailedProgress(issue));
                            _logger.LogWarning("Error durante la clasificación del archivo: {FilePath}. Error: {Error}", filePath, ex.ToString());
                            continue;
                        }
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    ScanIssue issue = new ScanIssue(
                        null,
                        nextDirectory,
                        ScanIssueError.DirectoryError,
                        $"No se pudieron enumerar los archivos de: {nextDirectory}",
                        ex.ToString());
                    issues.Add(issue);
                    progress?.Report(new DirectoryFailedProgress(issue));
                    _logger.LogWarning("No se pudieron enumerar los archivos de: {Directory}. Error: {Error}", nextDirectory, ex.ToString());
                }
                catch (IOException ex)
                {
                    ScanIssue issue = new ScanIssue(
                        null,
                        nextDirectory,
                        ScanIssueError.DirectoryError,
                        $"No se pudieron enumerar los archivos: {nextDirectory}",
                        ex.ToString());
                    issues.Add(issue);
                    progress?.Report(new DirectoryFailedProgress(issue));
                    _logger.LogWarning("No se pudieron enumerar los archivos de: {Directory}. Error: {Error}", nextDirectory, ex.ToString());
                }
            }
            _logger.LogInformation("Escaneo completado. Archivos encontrados: {FileCount}, Problemas encontrados: {IssueCount}", fileEntries.Count, issues.Count);
            return new ScanResult(fileEntries.ToArray(), issues.ToArray(), classificationResults.ToArray(), ScanStatus.Completed);
        }
        private bool IsExcludedPath(string path, string[] excludePaths)
        {
            if (excludePaths == null || excludePaths.Length == 0)
                return false;

            string fullPath = Path.GetFullPath(path);

            foreach (string excludedPath in excludePaths)
            {
                string normalizedExcluded = Path.TrimEndingDirectorySeparator(
                    Path.GetFullPath(excludedPath));

                // Caso 1: La ruta es exactamente igual a la excluida.
                if (string.Equals(
                    fullPath,
                    normalizedExcluded,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                // Caso 2: La ruta está dentro del directorio excluido.
                string excludedPrefix = Path.EndsInDirectorySeparator(normalizedExcluded)
                    ? normalizedExcluded
                    : normalizedExcluded + Path.DirectorySeparatorChar;

                if (fullPath.StartsWith(
                    excludedPrefix,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
