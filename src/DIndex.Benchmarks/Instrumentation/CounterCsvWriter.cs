using System.Globalization;
using System.Text;

namespace DIndex.Benchmarks.Instrumentation;

public static class CounterCsvWriter
{
    public static string Write(string directory, string algorithm, IReadOnlyList<CounterRow> rows)
    {
        Directory.CreateDirectory(directory);

        string path = Path.Combine(directory, $"counters-{algorithm}.csv");
        var sb = new StringBuilder();
        sb.AppendLine("Algorithm;Scenario;N;TotalOps;AvgOpsPerCall;OpsName");

        foreach (var row in rows)
        {
            sb.Append(row.Algorithm).Append(';');
            sb.Append(row.Scenario).Append(';');
            sb.Append(row.N.ToString(CultureInfo.InvariantCulture)).Append(';');
            sb.Append(row.TotalOps.ToString(CultureInfo.InvariantCulture)).Append(';');
            sb.Append(row.AvgOpsPerCall.ToString("F2", CultureInfo.InvariantCulture)).Append(';');
            sb.AppendLine(row.OpsName);
        }

        File.WriteAllText(path, sb.ToString());
        return path;
    }
}
