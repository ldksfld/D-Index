using System.Globalization;
using System.Windows.Data;

namespace DIndex.App.Converters;

public sealed class StringTruncateConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is not string s)
            return "";

        int maxLen;

        if (p is int len)
        {
            maxLen = len;
        }
        else if (p is string ps && int.TryParse(ps, out int parsed))
        {
            maxLen = parsed;
        }
        else
        {
            maxLen = 32;
        }

        return s.Length <= maxLen ? s : s[..maxLen] + "…";
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
