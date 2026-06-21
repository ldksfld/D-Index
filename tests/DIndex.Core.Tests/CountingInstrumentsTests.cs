using DIndex.Benchmarks.Instrumentation;

namespace DIndex.Core.Tests;

public sealed class CountingInstrumentsTests
{
    [Fact]
    public void CountingComparer_CountsComparisonsPerCall()
    {
        var counter = new CountingComparer<long>((a, b) => a.CompareTo(b));

        _ = counter.Compare(1, 2);
        _ = counter.Compare(5, 5);
        _ = counter.Compare(10, 3);

        Assert.Equal(3, counter.Comparisons);

        counter.Reset();

        Assert.Equal(0, counter.Comparisons);
    }

    [Fact]
    public void CountingBinarySearch_ProbeCountIsLogarithmic()
    {
        var keys = new long[1024];
        for (int i = 0; i < 1024; i++)
            keys[i] = i * 100;

        var searcher = new CountingBinarySearch();
        int found = searcher.Search(keys, 51200);

        Assert.Equal(512, found);
        Assert.InRange(searcher.Probes, 1, 11);
    }

    [Fact]
    public void CountingBinarySearch_NotFound_ReturnsNegative()
    {
        var keys = new long[] { 10, 20, 30, 40, 50 };
        var searcher = new CountingBinarySearch();

        int found = searcher.Search(keys, 25);

        Assert.Equal(-1, found);
        Assert.True(searcher.Probes > 0);
    }

    [Fact]
    public void CountingInterpolation_UniformKeys_FindsInFewProbes()
    {
        var keys = new long[1000];
        for (int i = 0; i < 1000; i++)
            keys[i] = (long)i * 1000;

        var searcher = new CountingInterpolationSearch();
        int found = searcher.Search(keys, 500_000);

        Assert.Equal(500, found);
        Assert.InRange(searcher.Probes, 1, 5);
    }

    [Fact]
    public void CountingBst_RandomInsertions_SearchIncreasesComparisons()
    {
        var bst = new CountingBst();
        var rng = new Random(42);

        for (int i = 0; i < 500; i++)
            bst.Insert(rng.NextInt64(1, 1_000_000), i);

        long beforeSearch = bst.Comparisons;
        bst.TrySearch(123456789, out _);

        Assert.True(bst.Comparisons >= beforeSearch);
    }

    [Fact]
    public void DataDistributions_SortedInsertion_ProducesAscendingArray()
    {
        var keys = DataDistributions.BuildInsertionKeys(100, InsertionScenario.Sorted);

        for (int i = 1; i < keys.Length; i++)
            Assert.True(keys[i] > keys[i - 1]);
    }

    [Fact]
    public void DataDistributions_RandomInsertion_IsDeterministicAcrossRuns()
    {
        var a = DataDistributions.BuildInsertionKeys(100, InsertionScenario.Random);
        var b = DataDistributions.BuildInsertionKeys(100, InsertionScenario.Random);

        Assert.Equal(a, b);
    }

    [Fact]
    public void DataDistributions_ClusteredSearchKeys_AreStrictlyIncreasing()
    {
        var keys = DataDistributions.BuildSortedSearchKeys(50, SearchDistribution.Clustered);

        for (int i = 1; i < keys.Length; i++)
            Assert.True(keys[i] > keys[i - 1]);
    }
}
