namespace DIndex.App.ViewModels;

public sealed record BenchmarkRow(
    string Method,
    string N,
    string MeanNs,
    string StdDev,
    string Alloc,
    string Job = "",
    string Distribution = "",
    string Median = "",
    string StdErr = "",
    string Ci = "",
    string ThroughputOpsSec = "");
