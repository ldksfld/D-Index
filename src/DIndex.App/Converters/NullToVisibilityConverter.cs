using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v is null || (v is string s && s.Length == 0)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
