using System.IO;
using DIndex.App.ViewModels;

namespace DIndex.App.Services;

public static class CounterCsvReader
{
    public static List<CounterDataRow> ReadAll(string directory)
    {
        var rows = new List<CounterDataRow>();

        if (!Directory.Exists(directory))
            return rows;

        var files = Directory.GetFiles(directory, "counters-*.csv");

        foreach (var file in files)
        {
            try
            {
                ReadOne(file, rows);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return rows;
    }

    private static void ReadOne(string file, List<CounterDataRow> rows)
    {
        var lines = File.ReadAllLines(file);
        if (lines.Length < 2)
            return;

        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split(';');
            if (parts.Length < 6) continue;

            if (!int.TryParse(parts[2], out int n)) continue;
            if (!long.TryParse(parts[3], out long total)) continue;
            if (!double.TryParse(parts[4], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double avg))
                continue;

            rows.Add(new CounterDataRow(parts[0], parts[1], n, total, avg, parts[5]));
        }
    }
}
