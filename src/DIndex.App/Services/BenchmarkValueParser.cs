using System.Globalization;

namespace DIndex.App.Services;

public static class BenchmarkValueParser
{
    public static double ParseMeanToNs(string mean)
    {
        if (string.IsNullOrWhiteSpace(mean))
            return 0;

        string s = mean.Trim();
        double mult = 1.0;

        if (s.EndsWith("ns", StringComparison.OrdinalIgnoreCase)) { mult = 1.0; s = s[..^2]; }
        else if (s.EndsWith("us", StringComparison.OrdinalIgnoreCase) || s.EndsWith("μs", StringComparison.OrdinalIgnoreCase)) { mult = 1_000.0; s = s[..^2]; }
        else if (s.EndsWith("ms", StringComparison.OrdinalIgnoreCase)) { mult = 1_000_000.0; s = s[..^2]; }
        else if (s.EndsWith("s", StringComparison.OrdinalIgnoreCase)) { mult = 1_000_000_000.0; s = s[..^1]; }

        s = s.Replace(" ", "").Trim();

        int lastDot = s.LastIndexOf('.');
        int lastComma = s.LastIndexOf(',');

        if (lastDot >= 0 && lastComma >= 0)
        {
            char thousands = lastDot > lastComma ? ',' : '.';
            s = s.Replace(thousands.ToString(), "");
            if (thousands == '.') s = s.Replace(',', '.');
        }
        else if (lastComma >= 0)
        {
            s = s.Replace(',', '.');
        }

        return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v)
            ? v * mult
            : 0;
    }
}
