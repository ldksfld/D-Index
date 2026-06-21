namespace DIndex.Benchmarks.Instrumentation;

public sealed record CounterRow(
    string Algorithm,
    string Scenario,
    int N,
    long TotalOps,
    double AvgOpsPerCall,
    string OpsName);
