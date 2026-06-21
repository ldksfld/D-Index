using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Benchmarks.Instrumentation;
using DIndex.Core.Search;

namespace DIndex.Benchmarks;

[Config(typeof(GcModeConfig))]
public class SortingBenchmark
{
    private long[] _data = null!;

    [Params(10_000, 100_000, 1_000_000)]
    public int N;

    [Params(
        SortDistribution.Random,
        SortDistribution.AlreadySorted,
        SortDistribution.ReverseSorted,
        SortDistribution.NearSorted,
        SortDistribution.ManyDuplicates)]
    public SortDistribution Distribution;

    [GlobalSetup]
    public void Setup()
    {
        _data = DataDistributions.BuildSortArray(N, Distribution);
    }

    [Benchmark(Baseline = true, Description = "QuickSort (custom, median-of-three)")]
    public void CustomQuickSort()
    {
        var copy = (long[])_data.Clone();
        QuickSorter.Sort<long>(copy, (a, b) => a.CompareTo(b));
    }

    [Benchmark(Description = "Array.Sort (BCL introsort)")]
    public void BuiltinArraySort()
    {
        var copy = (long[])_data.Clone();
        Array.Sort(copy);
    }
}
