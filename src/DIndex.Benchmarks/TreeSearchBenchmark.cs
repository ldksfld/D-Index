using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Benchmarks.Instrumentation;
using DIndex.Core.Indexing.Bst;

namespace DIndex.Benchmarks;

[Config(typeof(GcModeConfig))]
public class TreeSearchBenchmark
{
    private BinarySearchTree _bst = null!;
    private AvlTree _avl = null!;
    private SortedDictionary<long, int> _sortedDict = null!;
    private SortedList<long, int> _sortedList = null!;
    private Dictionary<long, int> _dict = null!;
    private long[] _linear = null!;
    private long _target;

    [Params(1_000, 10_000, 100_000, 1_000_000)]
    public int N;

    [Params(InsertionScenario.Random, InsertionScenario.Sorted)]
    public InsertionScenario Scenario;

    [GlobalSetup]
    public void Setup()
    {
        if (Scenario == InsertionScenario.Sorted && N > 100_000)
        {
            throw new NotSupportedException(
                $"BST Sorted insertion at N={N} would take O(N^2)=~{(long)N * N / 2:N0} ops. " +
                "Combination skipped; use --filter to include smaller N or Random scenario.");
        }

        var keys = DataDistributions.BuildInsertionKeys(N, Scenario);
        _bst = new BinarySearchTree();
        _avl = new AvlTree();
        _sortedDict = new SortedDictionary<long, int>();
        _sortedList = new SortedList<long, int>(N);
        _dict = new Dictionary<long, int>(N);
        _linear = new long[N];

        for (int i = 0; i < N; i++)
        {
            long k = keys[i];
            _bst.Insert(k, i);
            _avl.Insert(k, i);
            _sortedDict[k] = i;
            _sortedList[k] = i;
            _dict[k] = i;
            _linear[i] = k;
        }

        _target = keys[N / 2];
    }

    [Benchmark(Baseline = true, Description = "BST.TrySearch")]
    public int BstSearch()
    {
        _bst.TrySearch(_target, out int idx);
        return idx;
    }

    [Benchmark(Description = "AVL.TrySearch")]
    public int AvlSearch()
    {
        _avl.TrySearch(_target, out int idx);
        return idx;
    }

    [Benchmark(Description = "SortedDictionary.TryGetValue")]
    public int SortedDictionarySearch()
    {
        _sortedDict.TryGetValue(_target, out int idx);
        return idx;
    }

    [Benchmark(Description = "SortedList.TryGetValue")]
    public int SortedListSearch()
    {
        _sortedList.TryGetValue(_target, out int idx);
        return idx;
    }

    [Benchmark(Description = "Dictionary.TryGetValue")]
    public int DictionarySearch()
    {
        _dict.TryGetValue(_target, out int idx);
        return idx;
    }

    [Benchmark(Description = "Linear scan")]
    public int LinearSearch()
    {
        long target = _target;
        long[] data = _linear;

        for (int i = 0; i < data.Length; i++)
        {
            if (data[i] == target)
                return i;
        }
        return -1;
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _bst.Dispose();
        _avl.Dispose();
    }
}
