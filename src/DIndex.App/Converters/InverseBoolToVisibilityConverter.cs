using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v is true ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        return v is not Visibility.Visible;
    }
}
