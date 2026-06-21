using System.Drawing;
using System.IO;
using DIndex.App.ViewModels;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;

namespace DIndex.App.Services;

public static class ExcelReportBuilder
{
    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows)
        => Build(workDir, rows, []);

    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows, IReadOnlyList<CounterDataRow> counters)
    {
        if (rows.Count == 0)
            return null;

        try
        {
            string path = Path.Combine(workDir, $"analysis-{DateTime.Now:yyyyMMdd-HHmmss}.xlsx");

            using var package = new ExcelPackage();

            BuildSummary(package, rows);
            BuildGroupSheet(package, "BST_vs_Linear", FilterBst(rows));
            BuildGroupSheet(package, "Sorting", FilterSort(rows));
            BuildGroupSheet(package, "Searching", FilterSearch(rows));
            BuildGroupSheet(package, "Trees", FilterTrees(rows));
            BuildGroupSheet(package, "LinkedLists", FilterLinkedList(rows));
            BuildGroupSheet(package, "Crc32", FilterCrc(rows));
            BuildGroupSheet(package, "StoreInsert", FilterStore(rows));
            BuildGroupSheet(package, "SnapshotIO", FilterSnapshot(rows));
            BuildGroupSheet(package, "AllResults", rows);
            BuildComparisonSheet(package, rows);
            BuildCountersSheet(package, counters);

            package.SaveAs(new FileInfo(path));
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

    private static void BuildSummary(ExcelPackage pkg, IReadOnlyList<BenchmarkRow> rows)
    {
        var ws = pkg.Workbook.Worksheets.Add("Summary");
        ws.Cells[1, 1].Value = "D-Index Performance Analysis";
        ws.Cells[1, 1].Style.Font.Size = 16;
        ws.Cells[1, 1].Style.Font.Bold = true;

        ws.Cells[3, 1].Value = "Generated";
        ws.Cells[3, 2].Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        ws.Cells[4, 1].Value = "Total rows";
        ws.Cells[4, 2].Value = rows.Count;
        ws.Cells[5, 1].Value = "BenchmarkDotNet";
        ws.Cells[5, 2].Value = "0.14.0";
        ws.Cells[6, 1].Value = "Runtime";
        ws.Cells[6, 2].Value = ".NET 9, RyuJIT x64";
        ws.Cells[7, 1].Value = "Seed";
        ws.Cells[7, 2].Value = 42;

        ws.Cells[3, 1, 7, 1].Style.Font.Bold = true;
        ws.Cells[1, 1, 7, 2].AutoFitColumns();
    }

    private static void BuildGroupSheet(ExcelPackage pkg, string sheetName, IReadOnlyList<BenchmarkRow> rows)
    {
        if (rows.Count == 0)
            return;

        var ws = pkg.Workbook.Worksheets.Add(sheetName);

        ws.Cells[1, 1].Value = "Method";
        ws.Cells[1, 2].Value = "N";
        ws.Cells[1, 3].Value = "Mean";
        ws.Cells[1, 4].Value = "StdDev";
        ws.Cells[1, 5].Value = "Allocated";
        ws.Cells[1, 6].Value = "Mean_ns";
        ws.Cells[1, 7].Value = "Log10(Mean_ns)";
        ws.Cells[1, 8].Value = "Throughput_ops_per_s";
        ws.Cells[1, 9].Value = "Alloc_bytes";
        ws.Cells[1, 10].Value = "Label";

        var header = ws.Cells[1, 1, 1, 10];
        header.Style.Font.Bold = true;
        header.Style.Fill.PatternType = ExcelFillStyle.Solid;
        header.Style.Fill.BackgroundColor.SetColor(Color.LightSteelBlue);

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int row = i + 2;
            double ns = ParseMeanToNs(r.MeanNs);

            ws.Cells[row, 1].Value = r.Method;
            ws.Cells[row, 2].Value = r.N;
            ws.Cells[row, 3].Value = r.MeanNs;
            ws.Cells[row, 4].Value = r.StdDev;
            ws.Cells[row, 5].Value = r.Alloc;
            ws.Cells[row, 6].Value = ns;
            ws.Cells[row, 7].Value = ns > 0 ? Math.Log10(ns) : 0;
            ws.Cells[row, 8].Value = ns > 0 ? 1_000_000_000.0 / ns : 0;
            ws.Cells[row, 9].Value = ParseAllocBytes(r.Alloc);
            ws.Cells[row, 10].Value = $"{r.Method} @ {r.N}";
        }

        ws.Cells[1, 1, rows.Count + 1, 10].AutoFitColumns();

        if (rows.Count >= 2)
            AddGroupCharts(ws, sheetName, rows.Count);
    }

    private static void AddGroupCharts(ExcelWorksheet ws, string title, int dataRows)
    {
        int chartRow1 = dataRows + 3;
        int chartRow2 = chartRow1 + 24;

        AddChart(ws, $"chart-time-{title}", eChartType.ColumnClustered, 6,
            $"{title} — Mean time (ns, linear)", "Method @ N", "Mean (ns)", dataRows, chartRow1, 0);

        AddChart(ws, $"chart-logtime-{title}", eChartType.ColumnClustered, 7,
            $"{title} — Mean time (log10 ns)", "Method @ N", "log10(ns)", dataRows, chartRow1, 13);

        AddChart(ws, $"chart-tput-{title}", eChartType.ColumnClustered, 8,
            $"{title} — Throughput (ops/sec)", "Method @ N", "ops/sec", dataRows, chartRow2, 0);

        AddChart(ws, $"chart-alloc-{title}", eChartType.ColumnClustered, 9,
            $"{title} — Allocated (bytes)", "Method @ N", "bytes", dataRows, chartRow2, 13);
    }

    private static void AddChart(
        ExcelWorksheet ws,
        string id,
        eChartType type,
        int dataCol,
        string title,
        string xAxis,
        string yAxis,
        int dataRows,
        int rowPos,
        int colPos)
    {
        var chart = ws.Drawings.AddChart(id, type);
        chart.Title.Text = title;
        chart.SetPosition(rowPos, 0, colPos, 0);
        chart.SetSize(780, 380);

        var series = chart.Series.Add(
            ws.Cells[2, dataCol, dataRows + 1, dataCol],
            ws.Cells[2, 10, dataRows + 1, 10]);
        series.Header = title;

        chart.XAxis.Title.Text = xAxis;
        chart.YAxis.Title.Text = yAxis;
        chart.Legend.Position = eLegendPosition.Bottom;
    }

    private static double ParseAllocBytes(string alloc)
    {
        if (string.IsNullOrWhiteSpace(alloc) || alloc == "-" || alloc == "—")
            return 0;

        string s = alloc.Trim();
        double mult = 1.0;

        if (s.EndsWith("KB", StringComparison.OrdinalIgnoreCase)) { mult = 1024; s = s[..^2]; }
        else if (s.EndsWith("MB", StringComparison.OrdinalIgnoreCase)) { mult = 1024 * 1024; s = s[..^2]; }
        else if (s.EndsWith("GB", StringComparison.OrdinalIgnoreCase)) { mult = 1024L * 1024 * 1024; s = s[..^2]; }
        else if (s.EndsWith("B", StringComparison.OrdinalIgnoreCase)) { mult = 1; s = s[..^1]; }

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

        return double.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double v)
            ? v * mult
            : 0;
    }

    private static void BuildComparisonSheet(ExcelPackage pkg, IReadOnlyList<BenchmarkRow> rows)
    {
        var grouped = rows
            .Where(r => !string.IsNullOrEmpty(r.N))
            .GroupBy(r => r.N)
            .OrderBy(g => long.TryParse(g.Key, out long n) ? n : 0)
            .ToList();

        if (grouped.Count == 0) return;

        var ws = pkg.Workbook.Worksheets.Add("CrossN-Comparison");
        ws.Cells[1, 1].Value = "Method";

        for (int gi = 0; gi < grouped.Count; gi++)
            ws.Cells[1, 2 + gi].Value = $"N={grouped[gi].Key}";

        var allMethods = rows.Select(r => r.Method).Distinct().OrderBy(s => s).ToList();
        int rowIdx = 2;

        foreach (var m in allMethods)
        {
            ws.Cells[rowIdx, 1].Value = m;

            for (int gi = 0; gi < grouped.Count; gi++)
            {
                var match = grouped[gi].FirstOrDefault(r => r.Method == m);

                if (match != null)
                    ws.Cells[rowIdx, 2 + gi].Value = ParseMeanToNs(match.MeanNs);
            }

            rowIdx++;
        }

        var header = ws.Cells[1, 1, 1, grouped.Count + 1];
        header.Style.Font.Bold = true;
        header.Style.Fill.PatternType = ExcelFillStyle.Solid;
        header.Style.Fill.BackgroundColor.SetColor(Color.LightSteelBlue);

        ws.Cells[1, 1, rowIdx, grouped.Count + 1].AutoFitColumns();

        if (allMethods.Count >= 2 && grouped.Count >= 2)
        {
            var chart = ws.Drawings.AddChart("chart-cross-n", eChartType.ColumnClustered);
            chart.Title.Text = "Cross-method comparison at each N (ns)";
            chart.SetPosition(rowIdx + 1, 0, 0, 0);
            chart.SetSize(900, 400);

            for (int gi = 0; gi < grouped.Count; gi++)
            {
                int col = 2 + gi;
                var s = chart.Series.Add(
                    ws.Cells[2, col, rowIdx - 1, col],
                    ws.Cells[2, 1, rowIdx - 1, 1]);
                s.Header = $"N={grouped[gi].Key}";
            }

            chart.XAxis.Title.Text = "Method";
            chart.YAxis.Title.Text = "Mean time (ns)";
        }
    }

    private static void BuildCountersSheet(ExcelPackage pkg, IReadOnlyList<CounterDataRow> counters)
    {
        if (counters.Count == 0) return;

        var ws = pkg.Workbook.Worksheets.Add("Counters");

        ws.Cells[1, 1].Value = "Algorithm";
        ws.Cells[1, 2].Value = "Scenario";
        ws.Cells[1, 3].Value = "N";
        ws.Cells[1, 4].Value = "Total ops";
        ws.Cells[1, 5].Value = "Avg per call (measured)";
        ws.Cells[1, 6].Value = "Type";
        ws.Cells[1, 7].Value = "Theory log2(N)";
        ws.Cells[1, 8].Value = "Theory log2(log2(N))";
        ws.Cells[1, 9].Value = "Theory N";

        var header = ws.Cells[1, 1, 1, 9];
        header.Style.Font.Bold = true;
        header.Style.Fill.PatternType = ExcelFillStyle.Solid;
        header.Style.Fill.BackgroundColor.SetColor(Color.LightSteelBlue);

        for (int i = 0; i < counters.Count; i++)
        {
            var c = counters[i];
            int row = i + 2;
            ws.Cells[row, 1].Value = c.Algorithm;
            ws.Cells[row, 2].Value = c.Scenario;
            ws.Cells[row, 3].Value = c.N;
            ws.Cells[row, 4].Value = c.TotalOps;
            ws.Cells[row, 5].Value = c.AvgOpsPerCall;
            ws.Cells[row, 6].Value = c.OpsName;
            ws.Cells[row, 7].Value = c.N > 1 ? Math.Log2(c.N) : 0;
            ws.Cells[row, 8].Value = c.N > 4 ? Math.Log2(Math.Log2(c.N)) : 1;
            ws.Cells[row, 9].Value = c.N;
        }

        ws.Cells[1, 1, counters.Count + 1, 9].AutoFitColumns();

        if (counters.Count >= 2)
            AddCounterTheoryChart(ws, counters.Count);
    }

    private static void AddCounterTheoryChart(ExcelWorksheet ws, int rows)
    {
        var chart = ws.Drawings.AddChart("chart-counters-theory", eChartType.LineMarkers);
        chart.Title.Text = "Operations per call vs N — theory vs practice";
        chart.SetPosition(rows + 3, 0, 0, 0);
        chart.SetSize(1000, 450);

        var measured = chart.Series.Add(
            ws.Cells[2, 5, rows + 1, 5],
            ws.Cells[2, 3, rows + 1, 3]);
        measured.Header = "Measured (avg ops/call)";

        var log2 = chart.Series.Add(
            ws.Cells[2, 7, rows + 1, 7],
            ws.Cells[2, 3, rows + 1, 3]);
        log2.Header = "Theoretical O(log₂ n)";

        var loglog = chart.Series.Add(
            ws.Cells[2, 8, rows + 1, 8],
            ws.Cells[2, 3, rows + 1, 3]);
        loglog.Header = "Theoretical O(log₂ log₂ n)";

        chart.XAxis.Title.Text = "N";
        chart.YAxis.Title.Text = "Operations per call";
    }

    private static double ParseMeanToNs(string mean) => BenchmarkValueParser.ParseMeanToNs(mean);

    private static List<BenchmarkRow> FilterBst(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("Bst", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("Linear", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterSort(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("Sort", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("QuickSort", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterSearch(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("Interpolation", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("BinarySearch", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterTrees(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("Dictionary", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("TreeSearch", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterLinkedList(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("LinkedList", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("DoublyLinked", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterCrc(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("Crc", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterStore(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("Engine", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("Store", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("Append", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("AddRecord", StringComparison.OrdinalIgnoreCase)).ToList();

    private static List<BenchmarkRow> FilterSnapshot(IReadOnlyList<BenchmarkRow> rows)
        => rows.Where(r => r.Method.Contains("FileStream", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("MemoryMapped", StringComparison.OrdinalIgnoreCase) || r.Method.Contains("Snapshot", StringComparison.OrdinalIgnoreCase)).ToList();
}
