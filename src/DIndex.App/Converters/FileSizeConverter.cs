using System.Globalization;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class FileSizeConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is long size)
        {
            if (size < 1024)
                return $"{size} Б";

            if (size < 1024 * 1024)
                return $"{size / 1024.0:F1} КБ";

            if (size < 1024L * 1024 * 1024)
                return $"{size / (1024.0 * 1024):F1} МБ";

            return $"{size / (1024.0 * 1024 * 1024):F2} ГБ";
        }

        return "-";
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
