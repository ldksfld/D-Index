using BenchmarkDotNet.Running;
using DIndex.Benchmarks.Instrumentation;

if (args.Length > 0 && string.Equals(args[0], "--counters", StringComparison.OrdinalIgnoreCase))
{
    string outputDir = args.Length > 1
        ? args[1]
        : Path.Combine(AppContext.BaseDirectory, "BenchmarkDotNet.Artifacts", "counters");
    CounterRunner.Run(outputDir);
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
