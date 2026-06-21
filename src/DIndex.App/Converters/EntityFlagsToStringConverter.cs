using System.Globalization;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class EntityFlagsToStringConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is not byte flags)
            return "-";

        if ((flags & 0x02) != 0) return "Видалений";
        if ((flags & 0x04) != 0) return "Заблокований";
        if ((flags & 0x01) != 0) return "Активний";

        return "-";
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
