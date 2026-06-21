using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v is true ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        return v is Visibility.Visible;
    }
}
