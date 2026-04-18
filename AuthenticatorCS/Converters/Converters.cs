using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Authenticator.Converters;

internal sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
        => v is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => v is Visibility.Visible;
}

internal sealed class InverseBoolVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
        => v is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => v is not Visibility.Visible;
}

internal sealed class ProgressToColorConverter : IMultiValueConverter
{
    private static readonly SolidColorBrush Green  = new(System.Windows.Media.Color.FromRgb(0x3F, 0xB9, 0x50));
    private static readonly SolidColorBrush Yellow = new(System.Windows.Media.Color.FromRgb(0xD2, 0x99, 0x22));
    private static readonly SolidColorBrush Red    = new(System.Windows.Media.Color.FromRgb(0xF8, 0x51, 0x49));

    public object Convert(object[] values, Type t, object p, CultureInfo c)
    {
        if (values[0] is bool urgent && urgent) return Red;
        if (values[1] is bool expiring && expiring) return Yellow;
        return Green;
    }

    public object[] ConvertBack(object v, Type[] t, object p, CultureInfo c)
        => throw new NotSupportedException();
}

internal sealed class StringNotEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
        => v is string s && !string.IsNullOrEmpty(s) ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => throw new NotSupportedException();
}
