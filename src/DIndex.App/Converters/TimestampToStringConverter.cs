using System.Globalization;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class TimestampToStringConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is long ts && ts > 0)
            return DateTimeOffset.FromUnixTimeSeconds(ts).ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");

        return "-";
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
