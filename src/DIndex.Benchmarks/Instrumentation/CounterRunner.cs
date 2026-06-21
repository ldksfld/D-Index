using DIndex.Core.Search;

namespace DIndex.Benchmarks.Instrumentation;

public static class CounterRunner
{
    private static readonly int[] DefaultSizes = [1_000, 10_000, 100_000, 1_000_000];
    private const int SearchSampleCount = 1_000;

    public static void Run(string outputDirectory)
    {
        Console.WriteLine($"[counters] writing to {outputDirectory}");

        var bstRows = CollectBstSearchCounts();
        string bstPath = CounterCsvWriter.Write(outputDirectory, "bst-search", bstRows);
        Console.WriteLine($"[counters] BST search -> {bstPath} ({bstRows.Count} rows)");

        var avlRows = CollectAvlSearchCounts();
        string avlPath = CounterCsvWriter.Write(outputDirectory, "avl-search", avlRows);
        Console.WriteLine($"[counters] AVL search -> {avlPath} ({avlRows.Count} rows)");

        var sortRows = CollectQuickSortCounts();
        string sortPath = CounterCsvWriter.Write(outputDirectory, "quicksort", sortRows);
        Console.WriteLine($"[counters] QuickSort -> {sortPath} ({sortRows.Count} rows)");

        var interpRows = CollectInterpolationCounts();
        string interpPath = CounterCsvWriter.Write(outputDirectory, "interpolation-search", interpRows);
        Console.WriteLine($"[counters] Interpolation search -> {interpPath} ({interpRows.Count} rows)");

        var binRows = CollectBinarySearchCounts();
        string binPath = CounterCsvWriter.Write(outputDirectory, "binary-search", binRows);
        Console.WriteLine($"[counters] Binary search -> {binPath} ({binRows.Count} rows)");

        Console.WriteLine("[counters] done");
    }

    private static List<CounterRow> CollectBstSearchCounts()
    {
        var rows = new List<CounterRow>();
        foreach (var scenario in new[] { InsertionScenario.Random, InsertionScenario.Sorted })
        {
            foreach (int n in DefaultSizes)
            {
                if (scenario == InsertionScenario.Sorted && n > 100_000)
                {
                    continue;
                }

                var bst = BuildBst(n, scenario);
                var queries = DataDistributions.BuildInsertionKeys(n, scenario);
                long totalProbes = MeasureBstSearchProbes(bst, queries);
                rows.Add(BuildRow("BST", scenario.ToString(), n, totalProbes, "Comparisons"));
            }
        }
        return rows;
    }

    private static List<CounterRow> CollectAvlSearchCounts()
    {
        var rows = new List<CounterRow>();
        foreach (var scenario in new[] { InsertionScenario.Random, InsertionScenario.Sorted })
        {
            foreach (int n in DefaultSizes)
            {
                var avl = BuildAvl(n, scenario);
                var queries = DataDistributions.BuildInsertionKeys(n, scenario);
                long totalProbes = MeasureAvlSearchProbes(avl, queries);
                rows.Add(BuildRow("AVL", scenario.ToString(), n, totalProbes, "Comparisons"));
            }
        }
        return rows;
    }

    private static List<CounterRow> CollectQuickSortCounts()
    {
        var rows = new List<CounterRow>();
        foreach (SortDistribution distribution in Enum.GetValues<SortDistribution>())
        {
            foreach (int n in DefaultSizes)
            {
                var data = DataDistributions.BuildSortArray(n, distribution);
                long comparisons = MeasureQuickSortComparisons(data);
                rows.Add(new CounterRow("QuickSort", distribution.ToString(), n, comparisons, comparisons, "Comparisons"));
            }
        }
        return rows;
    }

    private static CountingAvl BuildAvl(int n, InsertionScenario scenario)
    {
        var avl = new CountingAvl();
        var keys = DataDistributions.BuildInsertionKeys(n, scenario);

        for (int i = 0; i < keys.Length; i++)
            avl.Insert(keys[i], i);

        avl.Reset();
        return avl;
    }

    private static long MeasureAvlSearchProbes(CountingAvl avl, long[] keys)
    {
        var rng = new Random(42);
        avl.Reset();
        int samples = Math.Min(SearchSampleCount, keys.Length);

        for (int i = 0; i < samples; i++)
        {
            long target = keys[rng.Next(keys.Length)];
            avl.TrySearch(target, out _);
        }

        return avl.Comparisons;
    }

    private static List<CounterRow> CollectInterpolationCounts()
    {
        return CollectSortedSearchCounts("InterpolationSearch", MeasureInterpolationProbes);
    }

    private static List<CounterRow> CollectBinarySearchCounts()
    {
        return CollectSortedSearchCounts("BinarySearch", MeasureBinarySearchProbes);
    }

    private static List<CounterRow> CollectSortedSearchCounts(
        string algorithmName,
        Func<long[], long> probeMeasure)
    {
        var rows = new List<CounterRow>();
        foreach (var distribution in new[] { SearchDistribution.Uniform, SearchDistribution.Clustered })
        {
            foreach (int n in DefaultSizes)
            {
                var keys = DataDistributions.BuildSortedSearchKeys(n, distribution);
                long totalProbes = probeMeasure(keys);
                rows.Add(BuildRow(algorithmName, distribution.ToString(), n, totalProbes, "Probes"));
            }
        }
        return rows;
    }

    private static CountingBst BuildBst(int n, InsertionScenario scenario)
    {
        var bst = new CountingBst();
        var keys = DataDistributions.BuildInsertionKeys(n, scenario);
        for (int i = 0; i < keys.Length; i++)
        {
            bst.Insert(keys[i], i);
        }
        bst.Reset();
        return bst;
    }

    private static long MeasureBstSearchProbes(CountingBst bst, long[] keys)
    {
        var rng = new Random(42);
        bst.Reset();
        int samples = Math.Min(SearchSampleCount, keys.Length);
        for (int i = 0; i < samples; i++)
        {
            long target = keys[rng.Next(keys.Length)];
            bst.TrySearch(target, out _);
        }
        return bst.Comparisons;
    }

    private static long MeasureQuickSortComparisons(long[] data)
    {
        var counter = new CountingComparer<long>((a, b) => a.CompareTo(b));
        var copy = (long[])data.Clone();
        QuickSorter.Sort<long>(copy, counter.AsComparison());
        return counter.Comparisons;
    }

    private static long MeasureInterpolationProbes(long[] sortedKeys)
    {
        var search = new CountingInterpolationSearch();
        var rng = new Random(42);
        int samples = Math.Min(SearchSampleCount, sortedKeys.Length);
        for (int i = 0; i < samples; i++)
        {
            long target = sortedKeys[rng.Next(sortedKeys.Length)];
            search.Search(sortedKeys, target);
        }
        return search.Probes;
    }

    private static long MeasureBinarySearchProbes(long[] sortedKeys)
    {
        var search = new CountingBinarySearch();
        var rng = new Random(42);
        int samples = Math.Min(SearchSampleCount, sortedKeys.Length);
        for (int i = 0; i < samples; i++)
        {
            long target = sortedKeys[rng.Next(sortedKeys.Length)];
            search.Search(sortedKeys, target);
        }
        return search.Probes;
    }

    private static CounterRow BuildRow(string algorithm, string scenario, int n, long totalProbes, string opsName)
    {
        double avg = (double)totalProbes / Math.Min(SearchSampleCount, n);
        return new CounterRow(algorithm, scenario, n, totalProbes, avg, opsName);
    }
}
