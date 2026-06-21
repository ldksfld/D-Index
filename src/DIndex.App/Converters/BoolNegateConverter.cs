using System.Globalization;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class BoolNegateConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v is not true;
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        return v is not true;
    }
}
