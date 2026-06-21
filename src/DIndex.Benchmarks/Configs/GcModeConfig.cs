using BenchmarkDotNet.Jobs;

namespace DIndex.Benchmarks.Configs;

public class GcModeConfig : BaseBenchmarkConfig
{
    public GcModeConfig()
    {
        AddJob(Job.Default
            .WithGcServer(false)
            .WithGcConcurrent(true)
            .WithId("Workstation"));

        AddJob(Job.Default
            .WithGcServer(true)
            .WithGcConcurrent(true)
            .WithId("Server"));
    }
}
