using CleanStats.Core;
using CleanStats.Core.Contracts;
using CleanStats.Core.Model;
using CleanStats.Core.Progress;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.Win32;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
namespace CleanStats.App;

public partial class MainWindow : System.Windows.Window
{
    private readonly IScanCoordinator _scanCoordinator;
    private readonly IFileCleaner _fileCleaner;
    public ObservableCollection<FileScanRow> rows { get; set; }

    public ChartsGraph chartsGraph { get; } = new();
    public ChartsGraph rowGraph { get; } = new();
    public ChartsGraph storageGraph { get; } = new();
    public ICollectionView filterCollection {  get; set; }
    private long _lastProgressUiUpdate;
    private bool _syncingSelection;
    private long _driveTotalBytes;
    private long _driveFreeBytes;
    private bool _driveInfoAvailable;

    public MainWindow(IScanCoordinator scanCoordinator, IFileCleaner fileCleaner)
    {
        InitializeComponent();
        DataContext = this;
        if (scanCoordinator == null)
        {
            throw new ArgumentNullException(nameof(scanCoordinator));
        }
        _scanCoordinator = scanCoordinator;
        _fileCleaner = fileCleaner ?? throw new ArgumentNullException(nameof(fileCleaner));
        _scanCoordinator.ProgressChanged += EventProgress;
        InitializeFileFilters();
    }
    private bool IncludeHiddenFiles => ChkOcultos.IsChecked == true;

    private void BtnCambiarRuta_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Seleccionar carpeta para analizar",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            TxtRuta.Text = dialog.FolderName;
        }
    }

    private async void BtnIniciar_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtRuta.Text) || !Directory.Exists(TxtRuta.Text))
        {
            MessageBox.Show("Por favor, seleccione una ruta válida para iniciar el escaneo.", "Ruta inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var options = new ScanOptions(TxtRuta.Text, [], IncludeHiddenFiles);
        rows = new ObservableCollection<FileScanRow>();
        BtnIniciar.IsEnabled = false;
        BtnCancelar.IsEnabled = true;
        try
        {
            var summary = await _scanCoordinator.StartScanAsync(options, CancellationToken.None);
            TxtEncontrados.Text = summary.FilesFound.ToString();
            TxtProcesados.Text = summary.FilesProcessed.ToString();
            TxtErrores.Text = summary.FilesFailed.ToString();
            var result = _scanCoordinator.CurrentResult;
            if (result != null)
            {
                var dictionaryClassificationResults =
                    result.Classifications.ToDictionary(cr => cr.FileEntryId);

                foreach (var fileEntry in ScanPresentationLimits.SelectForDisplay(result.FileEntries))
                {
                    if (!dictionaryClassificationResults.TryGetValue(
                            fileEntry.Id, out var classificationResult))
                    {
                        continue;
                    }

                    var fileScanRow = ConvertToFileScanRow(
                        fileEntry, classificationResult);
                    fileScanRow.IsSelected = fileScanRow.IsPreferredJunk;
                    fileScanRow.PropertyChanged += FileScanRow_PropertyChanged;
                    rows.Add(fileScanRow);
                }

                filterCollection = CollectionViewSource.GetDefaultView(rows);
                filterCollection.Filter = FileRowFilter;
                ListaArchivos.ItemsSource = filterCollection;
                ApplyFileFilters();
                SyncDataGridSelectionFromRows();
                LoadFileCategoryChart(result.Classifications);
                LoadStorageByCategory(result);
                LoadStorageSummary(result);
                RefreshDiskSpaceInfo(options.RootPath);
                UpdateCleanButtonState();
            }
            else
            {
                TxtConteo.Text = "0 archivos";
                ClearDiskSpaceInfo();
                UpdateCleanButtonState();
            }

            TxtEstado.Text = summary.Status.ToString();
            LoadSummary(summary);
            EspacioTotal.Text = ConvertSizeToReadableFormat(summary.TotalBytesScanned);
        }
        finally
        {
            BtnIniciar.IsEnabled = true;
            BtnCancelar.IsEnabled = false;
        }
    }


    private void EventProgress(object sender, NotificationProgress e)
    {
        long currentTime = Environment.TickCount64;

        if (currentTime - _lastProgressUiUpdate < 200)
            return;

        _lastProgressUiUpdate = currentTime;

        Dispatcher.BeginInvoke(() =>
        {
            TxtEncontrados.Text = e.Summary.FilesFound.ToString();
            TxtProcesados.Text = e.Summary.FilesProcessed.ToString();
            TxtErrores.Text = e.Summary.FilesFailed.ToString();
        });
    }

    private void BtnCancelar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _scanCoordinator.CancelScan();
            TxtEstado.Text = "Cancelando...";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cancelar el escaneo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ListaArchivos_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_syncingSelection || rows is null)
        {
            return;
        }

        // Extended sin modificadores reemplaza SelectedItems: sincronizar marcas con la selección del grid.
        _syncingSelection = true;
        try
        {
            foreach (FileScanRow added in e.AddedItems.OfType<FileScanRow>())
            {
                added.IsSelected = true;
            }

            foreach (FileScanRow removed in e.RemovedItems.OfType<FileScanRow>())
            {
                removed.IsSelected = false;
            }
        }
        finally
        {
            _syncingSelection = false;
        }

        UpdateCleanButtonState();
        UpdateCleanupEstimate();
    }

    /// <summary>
    /// Evita que el click del checkbox reemplace la selección del DataGrid (y desmarque el resto).
    /// El checkbox es multi-select independiente; Ctrl/Shift siguen vía SelectionChanged.
    /// </summary>
    private void FileCheckBox_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not System.Windows.Controls.CheckBox { DataContext: FileScanRow row })
        {
            return;
        }

        e.Handled = true;

        bool newValue = !row.IsSelected;
        row.IsSelected = newValue;

        _syncingSelection = true;
        try
        {
            if (newValue)
            {
                if (!ListaArchivos.SelectedItems.Contains(row))
                {
                    ListaArchivos.SelectedItems.Add(row);
                }
            }
            else
            {
                ListaArchivos.SelectedItems.Remove(row);
            }
        }
        finally
        {
            _syncingSelection = false;
        }

        UpdateCleanButtonState();
        UpdateCleanupEstimate();
    }

    private void FileScanRow_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FileScanRow.IsSelected))
        {
            UpdateCleanButtonState();
            UpdateCleanupEstimate();
        }
    }

    private void BtnSeleccionarBasura_Click(object sender, RoutedEventArgs e)
    {
        if (rows is null || rows.Count == 0)
        {
            return;
        }

        _syncingSelection = true;
        try
        {
            ListaArchivos.SelectedItems.Clear();
            foreach (var row in rows)
            {
                row.IsSelected = row.IsPreferredJunk;
                if (row.IsSelected)
                {
                    ListaArchivos.SelectedItems.Add(row);
                }
            }
        }
        finally
        {
            _syncingSelection = false;
        }

        UpdateCleanButtonState();
        UpdateCleanupEstimate();
    }

    private void SyncDataGridSelectionFromRows()
    {
        if (rows is null)
        {
            return;
        }

        _syncingSelection = true;
        try
        {
            ListaArchivos.SelectedItems.Clear();
            foreach (var row in rows.Where(r => r.IsSelected))
            {
                ListaArchivos.SelectedItems.Add(row);
            }
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void UpdateCleanButtonState()
    {
        int selectedCount = rows?.Count(r => r.IsSelected) ?? 0;
        bool enabled = selectedCount > 0;
        BtnLimpiar.IsEnabled = enabled;
        BtnLimpiarArchivos.IsEnabled = enabled;
        BtnLimpiar.Opacity = enabled ? 1.0 : 0.55;
        BtnLimpiarArchivos.Opacity = enabled ? 1.0 : 0.55;
    }

    private void RefreshDiskSpaceInfo(string rootPath)
    {
        try
        {
            string? root = Path.GetPathRoot(Path.GetFullPath(rootPath));
            if (string.IsNullOrWhiteSpace(root))
            {
                ClearDiskSpaceInfo();
                return;
            }

            var drive = new DriveInfo(root);
            if (!drive.IsReady)
            {
                ClearDiskSpaceInfo();
                return;
            }

            _driveTotalBytes = drive.TotalSize;
            _driveFreeBytes = drive.AvailableFreeSpace;
            _driveInfoAvailable = true;

            string label =
                $"{ConvertSizeToReadableFormat(_driveFreeBytes)} libres de {ConvertSizeToReadableFormat(_driveTotalBytes)}";
            TxtDiscoLibre.Text = label;
            TxtDiscoLibreStats.Text = label;
            UpdateCleanupEstimate();
        }
        catch
        {
            ClearDiskSpaceInfo();
        }
    }

    private void ClearDiskSpaceInfo()
    {
        _driveInfoAvailable = false;
        _driveTotalBytes = 0;
        _driveFreeBytes = 0;
        TxtDiscoLibre.Text = "—";
        TxtDiscoLibreStats.Text = "—";
        TxtDiscoTrasLimpieza.Text = "—";
        TxtDiscoTrasLimpiezaStats.Text = "—";
    }

    private void UpdateCleanupEstimate()
    {
        if (!_driveInfoAvailable)
        {
            TxtDiscoTrasLimpieza.Text = "—";
            TxtDiscoTrasLimpiezaStats.Text = "—";
            return;
        }

        long selectedBytes = rows?.Where(r => r.IsSelected).Sum(r => r.FileSize) ?? 0;
        long after = DiskSpaceEstimate.EstimateFreeAfterCleanup(
            _driveFreeBytes,
            selectedBytes,
            _driveTotalBytes);
        string label = ConvertSizeToReadableFormat(after);
        TxtDiscoTrasLimpieza.Text = label;
        TxtDiscoTrasLimpiezaStats.Text = label;
    }

    private async void BtnLimpiar_Click(object sender, RoutedEventArgs e)
    {
        if (rows is null || rows.Count == 0)
        {
            MessageBox.Show(
                "No hay archivos en la lista. Ejecute un escaneo primero.",
                "Limpiar selección",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var selected = rows.Where(r => r.IsSelected).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show(
                "Seleccione uno o más archivos en la pestaña Archivos.",
                "Limpiar selección",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        int preferred = selected.Count(r => r.IsPreferredJunk);
        int manual = selected.Count - preferred;
        long selectedBytes = selected.Sum(r => r.FileSize);

        string manualNote = manual > 0
            ? $"\n\nIncluye {manual} archivo(s) marcados manualmente (Otro / pendiente / sin clasificar)."
            : string.Empty;

        string estimateNote = _driveInfoAvailable
            ? $"\nEspacio estimado tras limpiar: {ConvertSizeToReadableFormat(DiskSpaceEstimate.EstimateFreeAfterCleanup(_driveFreeBytes, selectedBytes, _driveTotalBytes))}."
            : string.Empty;

        var confirm = MessageBox.Show(
            $"Se enviarán {selected.Count} archivo(s) a la Papelera de reciclaje " +
            $"({ConvertSizeToReadableFormat(selectedBytes)})." +
            manualNote +
            estimateNote +
            "\n\nNo se borran de forma permanente. ¿Continuar?",
            "Confirmar limpieza",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        BtnLimpiar.IsEnabled = false;
        BtnLimpiarArchivos.IsEnabled = false;
        BtnIniciar.IsEnabled = false;
        TxtEstado.Text = "Enviando a la Papelera...";

        try
        {
            var paths = selected.Select(r => r.FilePath).ToArray();
            FileCleanResult result = await _fileCleaner.SoftDeleteAsync(paths, CancellationToken.None);

            var removedPaths = new HashSet<string>(
                result.Items
                    .Where(i => i.Status == FileCleanItemStatus.SentToRecycleBin)
                    .Select(i => i.FilePath),
                StringComparer.OrdinalIgnoreCase);

            foreach (var row in selected.Where(r => removedPaths.Contains(r.FilePath)).ToList())
            {
                row.PropertyChanged -= FileScanRow_PropertyChanged;
                rows.Remove(row);
            }

            ApplyFileFilters();
            if (!string.IsNullOrWhiteSpace(TxtRuta.Text))
            {
                RefreshDiskSpaceInfo(TxtRuta.Text);
            }
            else
            {
                UpdateCleanupEstimate();
            }

            string failures = string.Join(
                Environment.NewLine,
                result.Items
                    .Where(i => i.Status == FileCleanItemStatus.Failed)
                    .Select(i => $"• {i.FilePath}: {i.ErrorMessage}"));

            if (result.FailedCount > 0)
            {
                MessageBox.Show(
                    $"Enviados a la Papelera: {result.SentToRecycleBinCount}\n" +
                    $"Omitidos: {result.SkippedCount}\n" +
                    $"Errores: {result.FailedCount}\n\n{failures}",
                    "Limpieza parcial",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                TxtEstado.Text = $"Limpieza parcial: {result.SentToRecycleBinCount} OK, {result.FailedCount} error(es).";
            }
            else
            {
                MessageBox.Show(
                    $"Se enviaron {result.SentToRecycleBinCount} archivo(s) a la Papelera de reciclaje.",
                    "Limpieza completada",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                TxtEstado.Text = $"Limpieza completada: {result.SentToRecycleBinCount} a la Papelera.";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"No se pudo completar la limpieza:\n{ex.Message}",
                "Error al limpiar",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            TxtEstado.Text = "Error durante la limpieza.";
        }
        finally
        {
            BtnIniciar.IsEnabled = true;
            UpdateCleanButtonState();
            UpdateCleanupEstimate();
        }
    }

    private FileScanRow ConvertToFileScanRow(FileEntry fileEntry, ClassificationResult classificationResult)
    {
        if (fileEntry == null)
        {
            throw new ArgumentNullException(nameof(fileEntry));
        }
        if (classificationResult == null)
        {
            throw new ArgumentNullException(nameof(classificationResult));
        }
        return new FileScanRow(
            fileEntry.FileName,
            fileEntry.FilePath,
            classificationResult.Category,
            classificationResult.Status,
            fileEntry.Size,
            ConvertSizeToReadableFormat(fileEntry.Size),
            ConvertStatusToReadableFormat(classificationResult.Status),
            ConvertCategoryToReadableFormat(classificationResult.Category),
            fileEntry.FileExtension
        );
    }
    private string ConvertSizeToReadableFormat(long sizeInBytes)
    {
        if (sizeInBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeInBytes), "El tamaño del archivo no puede ser negativo.");
        }
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = sizeInBytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##}{sizes[order]}";
    }
    private string ConvertStatusToReadableFormat(ClassificationStatus status)
    {
        return status switch
        {
            ClassificationStatus.Classified => "Clasificado",
            ClassificationStatus.Unclassified => "Sin clasificar",
            ClassificationStatus.PendingReview => "Pendiente de revisión",
            _ => "Desconocido",
        };
    }
    private string ConvertCategoryToReadableFormat(ClassificationCategory category)
    {
        return category switch
        {
            ClassificationCategory.Temporary => "Temporal",
            ClassificationCategory.Dump => "Dump",
            ClassificationCategory.Cache => "Cache",
            ClassificationCategory.Log => "Log",
            ClassificationCategory.Other => "Otro",
            _ => "Desconocido",
        };
    }
    private static SolidColorPaint GetCategoryColor(string category)
    {
        return category switch
        {
            "Temporary" => new(SKColor.Parse("#60CDFF")),
            "Cache" => new(SKColor.Parse("#6CCB5F")),
            "Log" => new(SKColor.Parse("#FCE100")),
            "Dump" => new(SKColor.Parse("#B4A0FF")),
            "Other" => new(SKColor.Parse("#9A9A9A")),
            _ => new(SKColor.Parse("#9A9A9A"))
        };
    }
    private static SolidColorPaint GetFileColor(string category)
    {
        return category switch
        {
            "Encontrados" => new(SKColor.Parse("#60CDFF")),
            "Procesados" => new(SKColor.Parse("#6CCB5F")),
            "Errores" => new(SKColor.Parse("#FF99A4")),
            _ => new(SKColor.Parse("#9A9A9A"))
        };
    }
    public void LoadSummary(ScanSummary summary)
    {
        var valores = new List<ItemData>
    {
        new() { nombre = "Encontrados", valor = summary.FilesFound, color = GetFileColor("Encontrados") },
        new() { nombre = "Procesados", valor = summary.FilesProcessed, color = GetFileColor("Procesados") },
        new() { nombre = "Errores", valor = summary.FilesFailed, color = GetFileColor("Errores") },
    };

        chartsGraph.ColumnChart(valores);
    }
    public void LoadFileCategoryChart(IEnumerable<ClassificationResult> classifications)
    {
        var filesByCategory = classifications
             .GroupBy(c => c.Category)
             .Select(gp => new ItemData
             {
                 nombre = ConvertCategoryToReadableFormat(gp.Key),
                 valor = gp.Count(),
                 color = GetCategoryColor(gp.Key.ToString())
             })
             .ToList();

        rowGraph.CategoryHorizontalBars(filesByCategory, isStorage: false);
    }
    public void LoadStorageByCategory(ScanResult result)
    {
        var filesById = result.FileEntries.ToDictionary(fe => fe.Id);
        var storageByCategory = result.Classifications
            .GroupBy(c => c.Category)
            .Select(gp => new ItemData
            {
                nombre = ConvertCategoryToReadableFormat(gp.Key),
                valor = gp.Sum(c =>
                    filesById.TryGetValue(c.FileEntryId, out var file)
                        ? file.Size
                        : 0L),
                color = GetCategoryColor(gp.Key.ToString())
            })
            .ToList();

        storageGraph.CategoryHorizontalBars(storageByCategory, isStorage: true);
    }
    public void LoadStorageSummary(ScanResult result)
    {
        var dictionaryClassificationResults = result.Classifications.ToDictionary(cr => cr.FileEntryId);
        var dictionaryFileEntries = result.FileEntries.ToDictionary(fe => fe.Id);
        EspacioPendiente.Text = ConvertSizeToReadableFormat(dictionaryClassificationResults
            .Where(kvp => kvp.Value.Status == ClassificationStatus.PendingReview)
            .Sum(kvp => dictionaryFileEntries[kvp.Key].Size));
        EspacioClasificado.Text = ConvertSizeToReadableFormat(dictionaryClassificationResults
            .Where(kvp => kvp.Value.Status == ClassificationStatus.Classified)
            .Sum(kvp => dictionaryFileEntries[kvp.Key].Size));
        EspacioSinClasificar.Text = ConvertSizeToReadableFormat(dictionaryClassificationResults
            .Where(kvp => kvp.Value.Status == ClassificationStatus.Unclassified)
            .Sum(kvp => dictionaryFileEntries[kvp.Key].Size));

    }

    private void InitializeFileFilters()
    {
        CmbCategoria.Items.Clear();
        CmbCategoria.Items.Add(FileScanRowFilter.AllCategoriesLabel);
        CmbCategoria.Items.Add("Temporal");
        CmbCategoria.Items.Add("Cache");
        CmbCategoria.Items.Add("Log");
        CmbCategoria.Items.Add("Dump");
        CmbCategoria.Items.Add("Otro");
        CmbCategoria.SelectedIndex = 0;

        CmbEstado.Items.Clear();
        CmbEstado.Items.Add(FileScanRowFilter.AllStatusesLabel);
        CmbEstado.Items.Add("Clasificado");
        CmbEstado.Items.Add("Pendiente de revisión");
        CmbEstado.Items.Add("Sin clasificar");
        CmbEstado.SelectedIndex = 0;
    }

    private void TxtBuscar_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        ApplyFileFilters();
    }

    private void FilterControl_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ApplyFileFilters();
    }

    private void ApplyFileFilters()
    {
        if (filterCollection is null)
        {
            return;
        }

        filterCollection.Refresh();
        UpdateVisibleCount();
        UpdateCleanButtonState();
        UpdateCleanupEstimate();
    }

    private bool FileRowFilter(object obj)
    {
        if (obj is not FileScanRow row)
        {
            return false;
        }

        string? category = CmbCategoria.SelectedItem as string;
        string? status = CmbEstado.SelectedItem as string;
        return FileScanRowFilter.Matches(row, TxtBuscar.Text, category, status);
    }

    private void UpdateVisibleCount()
    {
        if (rows is null)
        {
            TxtConteo.Text = "0 archivos";
            return;
        }

        int visible = filterCollection?.Cast<object>().Count() ?? rows.Count;
        TxtConteo.Text = visible == rows.Count
            ? $"{rows.Count} archivos"
            : $"{visible} mostrados de {rows.Count}";
    }

    public void SearchFiles(string param)
    {
        TxtBuscar.Text = param ?? string.Empty;
        ApplyFileFilters();
    }
}
