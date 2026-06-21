using System.IO;
using System.Text;
using DIndex.App.ViewModels;

namespace DIndex.App.Services;

public static class LatexReportBuilder
{
    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows)
        => Build(workDir, rows, []);

    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows, IReadOnlyList<CounterDataRow> counters)
    {
        if (rows.Count == 0)
            return null;

        try
        {
            string path = Path.Combine(workDir, $"analysis-{DateTime.Now:yyyyMMdd-HHmmss}.tex");
            var sb = new StringBuilder(16384);

            sb.AppendLine("\\documentclass[a4paper,11pt]{article}");
            sb.AppendLine("\\usepackage[T2A]{fontenc}");
            sb.AppendLine("\\usepackage[utf8]{inputenc}");
            sb.AppendLine("\\usepackage[ukrainian]{babel}");
            sb.AppendLine("\\usepackage{booktabs}");
            sb.AppendLine("\\usepackage{longtable}");
            sb.AppendLine("\\title{D-Index Performance Analysis}");
            sb.AppendLine($"\\date{{{DateTime.Now:yyyy-MM-dd HH:mm}}}");
            sb.AppendLine("\\begin{document}");
            sb.AppendLine("\\maketitle");
            sb.AppendLine();

            AppendSection(sb, "BST vs Linear", rows, r => r.Method.Contains("BST") || r.Method.Contains("Linear"));
            AppendSection(sb, "Sorting", rows, r => r.Method.Contains("Sort") || r.Method.Contains("QuickSort"));
            AppendSection(sb, "Searching", rows, r => r.Method.Contains("Interpolation") || r.Method.Contains("BinarySearch"));
            AppendSection(sb, "Tree indexes", rows, r => r.Method.Contains("Dictionary") || r.Method.Contains("TreeSearch"));
            AppendSection(sb, "Linked lists", rows, r => r.Method.Contains("LinkedList") || r.Method.Contains("DoublyLinked"));
            AppendSection(sb, "CRC32", rows, r => r.Method.Contains("Crc"));
            AppendSection(sb, "Store insert", rows, r => r.Method.Contains("Engine") || r.Method.Contains("Append") || r.Method.Contains("AddRecord"));
            AppendSection(sb, "Snapshot I/O", rows, r => r.Method.Contains("FileStream") || r.Method.Contains("MemoryMapped") || r.Method.Contains("Snapshot"));
            AppendCountersSection(sb, counters);

            sb.AppendLine("\\end{document}");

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

    private static void AppendSection(StringBuilder sb, string title, IReadOnlyList<BenchmarkRow> all, Func<BenchmarkRow, bool> pred)
    {
        var rows = all.Where(pred).ToList();
        if (rows.Count == 0) return;

        bool hasGc = rows.Any(r => !string.IsNullOrEmpty(r.Job));
        bool hasDist = rows.Any(r => !string.IsNullOrEmpty(r.Distribution));

        string columnSpec = "lr" + (hasGc ? "l" : "") + (hasDist ? "l" : "") + "rrr";
        var header = new StringBuilder("Method & N");
        if (hasGc) header.Append(" & GC");
        if (hasDist) header.Append(" & Distribution");
        header.Append(" & Mean & StdDev & Allocated \\\\");

        sb.AppendLine($"\\section{{{Escape(title)}}}");
        sb.AppendLine($"\\begin{{longtable}}{{{columnSpec}}}");
        sb.AppendLine("\\toprule");
        sb.AppendLine(header.ToString());
        sb.AppendLine("\\midrule");

        foreach (var r in rows)
            AppendLatexRow(sb, r, hasGc, hasDist);

        sb.AppendLine("\\bottomrule");
        sb.AppendLine("\\end{longtable}");
        sb.AppendLine();
    }

    private static void AppendLatexRow(StringBuilder sb, BenchmarkRow r, bool hasGc, bool hasDist)
    {
        sb.Append(Escape(r.Method)).Append(" & ").Append(Escape(r.N));
        if (hasGc) sb.Append(" & ").Append(Escape(r.Job));
        if (hasDist) sb.Append(" & ").Append(Escape(r.Distribution));
        sb.Append(" & ").Append(Escape(r.MeanNs))
          .Append(" & ").Append(Escape(r.StdDev))
          .Append(" & ").Append(Escape(r.Alloc))
          .AppendLine(" \\\\");
    }

    private static void AppendCountersSection(StringBuilder sb, IReadOnlyList<CounterDataRow> counters)
    {
        if (counters.Count == 0) return;

        sb.AppendLine("\\section{Operation counters (theory vs practice)}");
        sb.AppendLine("\\begin{longtable}{lllrrl}");
        sb.AppendLine("\\toprule");
        sb.AppendLine("Algorithm & Scenario & N & Total ops & Avg/call & Type \\\\");
        sb.AppendLine("\\midrule");

        foreach (var c in counters)
        {
            sb.Append(Escape(c.Algorithm)).Append(" & ")
              .Append(Escape(c.Scenario)).Append(" & ")
              .Append(c.N).Append(" & ")
              .Append(c.TotalOps).Append(" & ")
              .Append(c.AvgOpsPerCall.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(" & ")
              .Append(Escape(c.OpsName)).AppendLine(" \\\\");
        }

        sb.AppendLine("\\bottomrule");
        sb.AppendLine("\\end{longtable}");
        sb.AppendLine();
    }

    private static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;

        return s.Replace("\\", "\\textbackslash{}")
                .Replace("&", "\\&")
                .Replace("%", "\\%")
                .Replace("$", "\\$")
                .Replace("#", "\\#")
                .Replace("_", "\\_")
                .Replace("{", "\\{")
                .Replace("}", "\\}")
                .Replace("~", "\\textasciitilde{}")
                .Replace("^", "\\textasciicircum{}");
    }
}
