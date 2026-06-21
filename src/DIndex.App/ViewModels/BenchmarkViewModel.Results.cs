using System.IO;

namespace DIndex.App.ViewModels;

public sealed partial class BenchmarkViewModel
{
    private void ParseResults(string workDir, DateTime runStartedAtUtc)
    {
        string resultsDir = Path.Combine(workDir, "BenchmarkDotNet.Artifacts", "results");

        if (!Directory.Exists(resultsDir))
            return;

        var allowedN = BuildAllowedN();
        var allowedDist = DistributionFilter;
        var csvFiles = Directory.GetFiles(resultsDir, "*-report.csv");
        Array.Sort(csvFiles, (a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));

        foreach (var file in csvFiles)
        {
            if (File.GetLastWriteTimeUtc(file) < runStartedAtUtc)
                continue;

            try
            {
                ParseCsvFile(file, allowedN, allowedDist);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private HashSet<string> BuildAllowedN()
    {
        var allowed = new HashSet<string>();
        if (N1k) allowed.Add("1000");
        if (N10k) allowed.Add("10000");
        if (N100k) allowed.Add("100000");
        if (N1m) allowed.Add("1000000");
        return allowed;
    }

    private void ParseCsvFile(string file, HashSet<string> allowedN, HashSet<string> allowedDist)
    {
        var lines = File.ReadAllLines(file);
        if (lines.Length < 2) return;

        char sep = DetectSeparator(lines[0]);
        var header = ParseCsvLine(lines[0], sep);
        var idx = new CsvColumnIndex(header);

        if (idx.Method < 0 || idx.Mean < 0)
            return;

        for (int i = 1; i < lines.Length; i++)
        {
            var fields = ParseCsvLine(lines[i], sep);
            if (fields.Length <= idx.Method) continue;

            TryAddRow(fields, idx, allowedN, allowedDist);
        }
    }

    private void TryAddRow(string[] fields, CsvColumnIndex idx, HashSet<string> allowedN, HashSet<string> allowedDist)
    {
        string method = StripQuotes(SafeGet(fields, idx.Method));
        string n = SafeGet(fields, idx.N);
        string mean = SafeGet(fields, idx.Mean);
        string job = SafeGet(fields, idx.Job);
        string dist = SafeGet(fields, idx.Distribution);

        if (string.IsNullOrEmpty(dist))
            dist = SafeGet(fields, idx.Scenario);

        if (!string.IsNullOrEmpty(job) && !IsJobAllowed(job))
            return;

        if (string.IsNullOrEmpty(method) || string.IsNullOrEmpty(mean))
            return;

        bool nFilterApplies = !IsBufferSizeBenchmark(method);

        if (nFilterApplies && allowedN.Count > 0 && !string.IsNullOrEmpty(n) && !allowedN.Contains(n))
            return;

        if (allowedDist.Count > 0 && !string.IsNullOrEmpty(dist) && !allowedDist.Contains(dist))
            return;

        string median = SafeGet(fields, idx.Median);
        string stdErr = SafeGet(fields, idx.StdErr);
        string opsPerSec = SafeGet(fields, idx.Op);
        string throughput = string.IsNullOrEmpty(opsPerSec) ? ComputeThroughput(mean) : opsPerSec;
        string error = SafeGet(fields, idx.Error);
        string ci = string.IsNullOrEmpty(error) ? "" : $"±{error}";

        Rows.Add(new BenchmarkRow(
            Method: string.IsNullOrEmpty(method) ? "—" : method,
            N: string.IsNullOrEmpty(n) ? "—" : n,
            MeanNs: string.IsNullOrEmpty(mean) ? "—" : mean,
            StdDev: SafeGet(fields, idx.StdDev),
            Alloc: SafeGet(fields, idx.Alloc),
            Job: job,
            Distribution: dist,
            Median: median,
            StdErr: stdErr,
            Ci: ci,
            ThroughputOpsSec: throughput));
    }

    private static string ComputeThroughput(string mean)
    {
        double ns = DIndex.App.Services.BenchmarkValueParser.ParseMeanToNs(mean);
        if (ns <= 0) return "";

        double opsPerSec = 1_000_000_000.0 / ns;
        return opsPerSec switch
        {
            >= 1_000_000_000 => $"{opsPerSec / 1_000_000_000:F2} G op/s",
            >= 1_000_000 => $"{opsPerSec / 1_000_000:F2} M op/s",
            >= 1_000 => $"{opsPerSec / 1_000:F2} k op/s",
            _ => $"{opsPerSec:F0} op/s"
        };
    }

    private void FindHtmlReport(string workDir)
    {
        string resultsDir = Path.Combine(workDir, "BenchmarkDotNet.Artifacts", "results");

        if (!Directory.Exists(resultsDir))
            return;

        var htmlFiles = Directory.GetFiles(resultsDir, "*-report.html");

        if (htmlFiles.Length == 0)
            return;

        Array.Sort(htmlFiles, (a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));
        ReportPath = htmlFiles[0];
        HasReport = true;
    }

    private static bool IsBufferSizeBenchmark(string method)
        => method.Contains("Crc32", StringComparison.OrdinalIgnoreCase)
        || method.Contains("CRC32C", StringComparison.OrdinalIgnoreCase)
        || method.Contains("Entity writes", StringComparison.OrdinalIgnoreCase);

    private bool IsJobAllowed(string job)
    {
        bool isServer = job.Contains("Server", StringComparison.OrdinalIgnoreCase);
        bool isWorkstation = job.Contains("Workstation", StringComparison.OrdinalIgnoreCase);

        if (!isServer && !isWorkstation)
            return true;

        if (isServer && !GcServer) return false;
        if (isWorkstation && !GcWorkstation) return false;
        return true;
    }

    private readonly struct CsvColumnIndex
    {
        public int Method { get; }
        public int N { get; }
        public int Mean { get; }
        public int StdDev { get; }
        public int Alloc { get; }
        public int Job { get; }
        public int Distribution { get; }
        public int Scenario { get; }
        public int Median { get; }
        public int StdErr { get; }
        public int Op { get; }
        public int Error { get; }

        public CsvColumnIndex(string[] header)
        {
            Method = IndexOf(header, "Method");
            N = IndexOf(header, "N");
            Mean = IndexOf(header, "Mean");
            StdDev = IndexOf(header, "StdDev");
            Alloc = IndexOf(header, "Allocated");
            Job = IndexOf(header, "Job");
            Distribution = IndexOf(header, "Distribution");
            Scenario = IndexOf(header, "Scenario");
            Median = IndexOf(header, "Median");
            StdErr = IndexOf(header, "StdErr");
            Op = IndexOf(header, "Op/s");
            Error = IndexOf(header, "Error");
        }
    }
}
