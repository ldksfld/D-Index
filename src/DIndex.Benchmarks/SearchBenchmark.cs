using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Benchmarks.Instrumentation;
using DIndex.Core.Search;

namespace DIndex.Benchmarks;

[Config(typeof(DefaultJobConfig))]
public class SearchBenchmark
{
    private long[] _sortedKeys = null!;
    private long _target;

    [Params(1_000, 10_000, 100_000, 1_000_000)]
    public int N;

    [Params(SearchDistribution.Uniform, SearchDistribution.Clustered)]
    public SearchDistribution Distribution;

    [GlobalSetup]
    public void Setup()
    {
        _sortedKeys = DataDistributions.BuildSortedSearchKeys(N, Distribution);
        _target = _sortedKeys[N / 2];
    }

    [Benchmark(Baseline = true, Description = "InterpolationSearch O(log log n)")]
    public int CustomInterpolation()
    {
        return InterpolationSearcher.Search(_sortedKeys, _target);
    }

    [Benchmark(Description = "Array.BinarySearch O(log n)")]
    public int BuiltinBinarySearch()
    {
        return Array.BinarySearch(_sortedKeys, _target);
    }
}
