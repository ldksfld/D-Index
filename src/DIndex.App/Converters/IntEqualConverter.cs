using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class IntEqualConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v is int intVal
            && p is string pStr
            && int.TryParse(pStr, out int expected)
            && intVal == expected;
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        return v is true && p is string pStr && int.TryParse(pStr, out int val)
            ? val
            : DependencyProperty.UnsetValue;
    }
}
