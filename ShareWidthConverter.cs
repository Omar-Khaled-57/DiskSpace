using System;
using System.Globalization;
using System.Windows.Data;

namespace DiskSpace;

// Converts a 0-1 share fraction into the pixel width of the SHARE pill (track width via ConverterParameter).
// Binding Width instead of scaling with ScaleTransform keeps the semicircular caps round at every size.
public sealed class ShareWidthConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        double fraction = value is double f ? Math.Clamp(f, 0, 1) : 0;
        double trackWidth = parameter is double w ? w :
            double.TryParse(parameter?.ToString(), NumberStyles.Float, culture, out double parsed) ? parsed : 150;
        if (fraction <= 0) return 0.0;
        // Keep any nonzero share at least one pill diameter wide (8px pill height in MainWindow.xaml).
        return Math.Max(fraction * trackWidth, 8.0);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
