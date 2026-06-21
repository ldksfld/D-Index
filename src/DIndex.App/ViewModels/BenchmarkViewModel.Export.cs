using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.Input;
using DIndex.App.Services;

namespace DIndex.App.ViewModels;

public sealed partial class BenchmarkViewModel
{
    [RelayCommand]
    private void ExportExcel()
    {
        if (Rows.Count == 0)
        {
            SetError("Немає даних для експорту. Спочатку запустіть аналіз.");
            return;
        }

        string workDir = ResolveExportDirectory();
        string? path = ExcelReportBuilder.Build(workDir, Rows, Counters);

        if (path is null)
        {
            SetError("Не вдалося створити Excel-файл. Перевірте права доступу.");
            return;
        }

        ExcelPath = path;
        HasExcel = true;
        ProgressText = $"Excel-звіт збережено: {path}";
    }

    [RelayCommand]
    private void OpenExcel()
    {
        if (!HasExcel || string.IsNullOrEmpty(ExcelPath))
            return;

        try
        {
            Process.Start(new ProcessStartInfo(ExcelPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetError($"Не вдалося відкрити Excel-файл: {ex.Message}");
        }
    }

    [RelayCommand]
    private void OpenCsvFolder()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string[] candidates =
        {
            Path.Combine(baseDir, "BenchmarkDotNet.Artifacts", "results"),
            Path.Combine(baseDir, "..", "..", "..", "..", "DIndex.Benchmarks", "bin", "Release", "net9.0", "BenchmarkDotNet.Artifacts", "results"),
            Path.Combine(baseDir, "..", "src", "DIndex.Benchmarks", "bin", "Release", "net9.0", "BenchmarkDotNet.Artifacts", "results")
        };

        foreach (var dir in candidates)
        {
            try
            {
                string full = Path.GetFullPath(dir);

                if (Directory.Exists(full))
                {
                    Process.Start(new ProcessStartInfo(full) { UseShellExecute = true });
                    ProgressText = $"Папка з CSV: {full}";
                    return;
                }
            }
            catch (ArgumentException) { }
            catch (PathTooLongException) { }
        }

        SetError("Папка з CSV-результатами не знайдена. Спочатку запустіть аналіз.");
    }

    [RelayCommand]
    private void ExportMarkdown()
    {
        if (Rows.Count == 0)
        {
            SetError("Немає даних для експорту.");
            return;
        }

        string? path = MarkdownReportBuilder.Build(ResolveExportDirectory(), Rows, Counters);

        if (path is null)
        {
            SetError("Не вдалося створити markdown-файл.");
            return;
        }

        MarkdownPath = path;
        HasMarkdown = true;
        ProgressText = $"Markdown збережено: {path}";
    }

    [RelayCommand]
    private void ExportArticle()
    {
        if (Rows.Count == 0)
        {
            SetError("Немає даних для статті. Спочатку запустіть аналіз.");
            return;
        }

        string? path = ArticleSkeletonBuilder.Build(ResolveExportDirectory(), Rows, Counters);

        if (path is null)
        {
            SetError("Не вдалося створити каркас статті.");
            return;
        }

        ProgressText = $"Каркас статті збережено: {path}";
    }

    [RelayCommand]
    private void ExportLatex()
    {
        if (Rows.Count == 0)
        {
            SetError("Немає даних для експорту.");
            return;
        }

        string? path = LatexReportBuilder.Build(ResolveExportDirectory(), Rows, Counters);

        if (path is null)
        {
            SetError("Не вдалося створити LaTeX-файл.");
            return;
        }

        LatexPath = path;
        HasLatex = true;
        ProgressText = $"LaTeX збережено: {path}";
    }

    private static string ResolveExportDirectory()
    {
        string? envDir = Environment.GetEnvironmentVariable("DINDEX_REPORT_DIR");

        if (!string.IsNullOrEmpty(envDir) && Directory.Exists(envDir))
            return envDir;

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string fallback = Path.Combine(baseDir, "BenchmarkDotNet.Artifacts");

        Directory.CreateDirectory(fallback);
        return fallback;
    }

    private void RebuildBars()
    {
        Bars.Clear();

        if (Rows.Count == 0)
            return;

        var parsed = Rows
            .Select(r => (Row: r, Ns: BenchmarkValueParser.ParseMeanToNs(r.MeanNs)))
            .Where(t => t.Ns > 0)
            .ToList();

        if (parsed.Count == 0)
            return;

        double maxLog = Math.Log10(parsed.Max(t => t.Ns) + 1);
        const double maxHeight = 110.0;
        const double minHeight = 6.0;

        foreach (var (row, ns) in parsed)
        {
            double height = maxLog > 0
                ? Math.Max(minHeight, Math.Log10(ns + 1) / maxLog * maxHeight)
                : minHeight;

            string shortMethod = row.Method.Length > 22 ? row.Method[..22] + "…" : row.Method;
            string label = $"{shortMethod}@{row.N}";
            string tip = $"{row.Method}\nN={row.N}\nMean={row.MeanNs}\nStdDev={row.StdDev}\nAlloc={row.Alloc}";

            Bars.Add(new BenchmarkBar(label, row.MeanNs, height, tip));
        }
    }
}
