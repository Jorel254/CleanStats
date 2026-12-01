using System.Collections.ObjectModel;
using System.Windows.Media;
using CleanStats.Core;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace CleanStats.App;

public class ItemData
{
    public string nombre { get; set; } = string.Empty;
    public long valor { get; set; }
    public SolidColorPaint color { get; set; } = new(SKColors.Gray);
}

public sealed class ChartLegendEntry
{
    public string Name { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public Brush Swatch { get; init; } = Brushes.Gray;
}

public class ChartsGraph
{
    public ObservableCollection<ISeries> Series { get; } = [];
    public ObservableCollection<ChartLegendEntry> LegendEntries { get; } = [];
    public Axis[] XAxes { get; private set; } = [];

    public void PieChart(IEnumerable<ItemData> items, bool isStorage = false)
    {
        Series.Clear();
        LegendEntries.Clear();

        var data = items.ToList();
        var total = data.Sum(x => (double)x.valor);

        var pieSeries = new PieSeries<double>
        {
            Name = "Categorías",
            InnerRadius = 70,
            Values = data.Select(x => (double)x.valor).ToArray(),
            ToolTipLabelFormatter = point =>
            {
                if (isStorage)
                {
                    int index = (int)point.Index;
                    var item = data[index];

                    double percentage = total > 0
                        ? item.valor / total * 100
                        : 0;

                    return $"{item.nombre}: {FormatBytes(item.valor)} ({percentage:N2}%)";
                }
                else
                {
                    int index = (int)point.Index;
                    var item = data[index];
                    return $"{item.nombre}: {item.valor}";
                }
            }
        };

        // Cada porción recibe su propio color.
        pieSeries.PointMeasured += point =>
        {
            int index = (int)point.Index;
            point.Context.Visual.Fill = data[index].color;
        };

        Series.Add(pieSeries);
    }

    /// <summary>
    /// Donut por categoría: una serie por ítem, etiquetas y leyenda con valor/% (fácil de leer).
    /// </summary>
    public void CategoryBreakdownChart(IEnumerable<ItemData> items, bool isStorage = false)
    {
        Series.Clear();
        LegendEntries.Clear();

        var data = items
            .Where(x => x.valor > 0)
            .OrderByDescending(x => x.valor)
            .ToList();
        long total = data.Sum(x => x.valor);

        foreach (var item in data)
        {
            string percentText = ChartShareFormatting.FormatPercent(item.valor, total);
            string valueText = isStorage
                ? FormatBytes(item.valor)
                : item.valor.ToString("N0");
            string detail = $"{valueText} · {percentText}";

            Series.Add(new PieSeries<double>
            {
                Name = item.nombre,
                Values = [(double)item.valor],
                InnerRadius = 55,
                Fill = item.color,
                Stroke = null,
                DataLabelsPaint = new SolidColorPaint(SKColors.White),
                DataLabelsSize = 12,
                DataLabelsPosition = PolarLabelsPosition.Middle,
                DataLabelsFormatter = _ => percentText,
                ToolTipLabelFormatter = _ => $"{item.nombre}: {valueText} ({percentText})",
            });

            LegendEntries.Add(new ChartLegendEntry
            {
                Name = item.nombre,
                Detail = detail,
                Swatch = ToBrush(item.color),
            });
        }
    }

    public void ColumnChart(IEnumerable<ItemData> items)
    {
        Series.Clear();
        LegendEntries.Clear();

        var data = items.ToList();

        XAxes =
        [
            new Axis
            {
                Labels = ["Valores"]
            }
        ];

        foreach (var item in data)
        {
            Series.Add(new ColumnSeries<double>
            {
                Name = item.nombre,
                Values = [(double)item.valor],
                Fill = item.color
            });
        }
    }

    public void SlimGauge(IEnumerable<ItemData> items)
    {
        Series.Clear();
        LegendEntries.Clear();

        var data = items.ToList();

        foreach (var item in data)
        {
            Series.Add(new PieSeries<double>
            {
                Name = item.nombre,
                Values = [Math.Clamp(item.valor, 0, 100)],
                InnerRadius = 75,
                RelativeOuterRadius = 100,
                RelativeInnerRadius = 100,
                Fill = item.color,
                MaxRadialColumnWidth = 10,
                IsHoverable = false,

                // Mostrar etiquetas
                DataLabelsPaint = new SolidColorPaint(SKColors.White),
                DataLabelsSize = 16,
                DataLabelsFormatter = point =>
                    $"{item.nombre}",
            });
        }
    }

    public string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];

        double size = bytes;
        int order = 0;

        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }

        return $"{size:N2} {sizes[order]}";
    }

    private static SolidColorBrush ToBrush(SolidColorPaint paint)
    {
        SKColor c = paint.Color;
        var brush = new SolidColorBrush(Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue));
        brush.Freeze();
        return brush;
    }
}
