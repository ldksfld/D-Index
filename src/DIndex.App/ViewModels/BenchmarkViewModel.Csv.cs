using System.Text;

namespace DIndex.App.ViewModels;

public sealed partial class BenchmarkViewModel
{
    private static int IndexOf(string[] arr, string value)
    {
        for (int i = 0; i < arr.Length; i++)
        {
            if (string.Equals(arr[i], value, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    private static string SafeGet(string[] arr, int index)
        => index >= 0 && index < arr.Length ? arr[index] : "";

    private static string StripQuotes(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (s.Length >= 2 && s[0] == '\'' && s[^1] == '\'')
            return s[1..^1];
        return s;
    }

    private static char DetectSeparator(string headerLine)
    {
        int semis = 0;
        int commas = 0;
        int tabs = 0;
        bool inQuote = false;

        foreach (char c in headerLine)
        {
            if (c == '"')
            {
                inQuote = !inQuote;
                continue;
            }

            if (inQuote)
                continue;

            if (c == ';')
                semis++;
            else if (c == ',')
                commas++;
            else if (c == '\t')
                tabs++;
        }

        if (semis >= commas && semis >= tabs)
            return ';';

        if (tabs >= commas)
            return '\t';

        return ',';
    }

    private static string[] ParseCsvLine(string line, char sep)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        bool inQuote = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuote && i + 1 < line.Length && line[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else
                {
                    inQuote = !inQuote;
                }
                continue;
            }

            if (c == sep && !inQuote)
            {
                fields.Add(sb.ToString().Trim());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        fields.Add(sb.ToString().Trim());
        return fields.ToArray();
    }
}
