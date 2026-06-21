namespace DIndex.App.ViewModels;

public sealed record CounterDataRow(
    string Algorithm,
    string Scenario,
    int N,
    long TotalOps,
    double AvgOpsPerCall,
    string OpsName);
