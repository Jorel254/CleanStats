using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CleanStats.App;

/// <summary>
/// Convierte un share 0..1 a GridLength* para el tramo lleno; parámetro "remainder" da el resto.
/// </summary>
public sealed class ShareToGridLengthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double share = value switch
        {
            double d => d,
            float f => f,
            int i => i,
            _ => 0,
        };

        share = Math.Clamp(share, 0, 1);
        bool remainder = parameter is string s
            && s.Equals("remainder", StringComparison.OrdinalIgnoreCase);
        double star = remainder ? 1 - share : share;
        if (star < 0.0001)
        {
            star = 0.0001;
        }

        return new GridLength(star, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
