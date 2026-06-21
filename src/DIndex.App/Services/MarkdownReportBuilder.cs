using System.IO;
using System.Text;
using DIndex.App.ViewModels;

namespace DIndex.App.Services;

public static class MarkdownReportBuilder
{
    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows)
        => Build(workDir, rows, []);

    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows, IReadOnlyList<CounterDataRow> counters)
    {
        if (rows.Count == 0)
            return null;

        try
        {
            string path = Path.Combine(workDir, $"analysis-{DateTime.Now:yyyyMMdd-HHmmss}.md");
            var sb = new StringBuilder(16384);

            sb.AppendLine("# D-Index Performance Analysis");
            sb.AppendLine();
            sb.AppendLine($"_Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}_");
            sb.AppendLine();
            sb.AppendLine("Runtime: .NET 9, RyuJIT x64, BenchmarkDotNet 0.14.0. Random seed = 42.");
            sb.AppendLine();

            AppendGroup(sb, "BST vs Linear", rows, r => r.Method.Contains("BST") || r.Method.Contains("Linear"));
            AppendGroup(sb, "Sorting", rows, r => r.Method.Contains("Sort") || r.Method.Contains("QuickSort"));
            AppendGroup(sb, "Searching", rows, r => r.Method.Contains("Interpolation") || r.Method.Contains("BinarySearch"));
            AppendGroup(sb, "Tree indexes", rows, r => r.Method.Contains("Dictionary") || r.Method.Contains("TreeSearch"));
            AppendGroup(sb, "Linked lists", rows, r => r.Method.Contains("LinkedList") || r.Method.Contains("DoublyLinked"));
            AppendGroup(sb, "CRC32", rows, r => r.Method.Contains("Crc"));
            AppendGroup(sb, "Store insert", rows, r => r.Method.Contains("Engine") || r.Method.Contains("Append") || r.Method.Contains("AddRecord"));
            AppendGroup(sb, "Snapshot I/O", rows, r => r.Method.Contains("FileStream") || r.Method.Contains("MemoryMapped") || r.Method.Contains("Snapshot"));
            AppendCounters(sb, counters);

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return path;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void AppendGroup(StringBuilder sb, string title, IReadOnlyList<BenchmarkRow> all, Func<BenchmarkRow, bool> pred)
    {
        var rows = all.Where(pred).ToList();
        if (rows.Count == 0) return;

        bool hasGc = rows.Any(r => !string.IsNullOrEmpty(r.Job));
        bool hasDist = rows.Any(r => !string.IsNullOrEmpty(r.Distribution));

        sb.AppendLine($"## {title}");
        sb.AppendLine();

        var header = new StringBuilder("| Method | N |");
        var separator = new StringBuilder("|---|---:|");
        if (hasGc) { header.Append(" GC |"); separator.Append("---|"); }
        if (hasDist) { header.Append(" Distribution |"); separator.Append("---|"); }
        header.Append(" Mean | StdDev | Allocated |");
        separator.Append("---:|---:|---:|");

        sb.AppendLine(header.ToString());
        sb.AppendLine(separator.ToString());

        foreach (var r in rows)
        {
            var line = new StringBuilder("| ");
            line.Append(Escape(r.Method)).Append(" | ").Append(Escape(r.N)).Append(" |");
            if (hasGc) line.Append(' ').Append(Escape(r.Job)).Append(" |");
            if (hasDist) line.Append(' ').Append(Escape(r.Distribution)).Append(" |");
            line.Append(' ').Append(Escape(r.MeanNs)).Append(" | ").Append(Escape(r.StdDev)).Append(" | ").Append(Escape(r.Alloc)).Append(" |");
            sb.AppendLine(line.ToString());
        }

        sb.AppendLine();
    }

    private static void AppendCounters(StringBuilder sb, IReadOnlyList<CounterDataRow> counters)
    {
        if (counters.Count == 0) return;

        sb.AppendLine("## Operation counters (theory vs practice)");
        sb.AppendLine();
        sb.AppendLine("| Algorithm | Scenario | N | Total ops | Avg per call | Type |");
        sb.AppendLine("|---|---|---:|---:|---:|---|");

        foreach (var c in counters)
        {
            sb.AppendLine($"| {Escape(c.Algorithm)} | {Escape(c.Scenario)} | {c.N} | {c.TotalOps} | {c.AvgOpsPerCall:F2} | {Escape(c.OpsName)} |");
        }

        sb.AppendLine();
    }

    private static string Escape(string s)
        => s.Replace("|", "\\|");
}
