using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Core.Indexing.LinkedList;

namespace DIndex.Benchmarks;

[Config(typeof(DefaultJobConfig))]
public class LinkedListBenchmark
{
    private DoublyLinkedList<long> _customPrefilled = null!;
    private LinkedList<long> _bclPrefilled = null!;
    private long _findTarget;

    [Params(1_000, 10_000, 100_000, 1_000_000)]
    public int N;

    [GlobalSetup]
    public void Setup()
    {
        _customPrefilled = new DoublyLinkedList<long>();
        _bclPrefilled = new LinkedList<long>();

        for (int i = 0; i < N; i++)
        {
            _customPrefilled.AddLast(i);
            _bclPrefilled.AddLast(i);
        }

        _findTarget = N / 2;
    }

    [Benchmark(Baseline = true, Description = "Custom AddLast x N")]
    public int CustomAddLast()
    {
        var list = new DoublyLinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddLast(i);

        return list.Count;
    }

    [Benchmark(Description = "BCL AddLast x N")]
    public int BclAddLast()
    {
        var list = new LinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddLast(i);

        return list.Count;
    }

    [Benchmark(Description = "Custom AddFirst x N")]
    public int CustomAddFirst()
    {
        var list = new DoublyLinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddFirst(i);

        return list.Count;
    }

    [Benchmark(Description = "BCL AddFirst x N")]
    public int BclAddFirst()
    {
        var list = new LinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddFirst(i);

        return list.Count;
    }

    [Benchmark(Description = "Custom TryRemoveFirst x N")]
    public int CustomRemoveFirstAll()
    {
        var list = new DoublyLinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddLast(i);

        int removed = 0;
        while (list.TryRemoveFirst(out _))
            removed++;

        return removed;
    }

    [Benchmark(Description = "BCL RemoveFirst x N")]
    public int BclRemoveFirstAll()
    {
        var list = new LinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddLast(i);

        int removed = 0;
        while (list.First is not null)
        {
            list.RemoveFirst();
            removed++;
        }

        return removed;
    }

    [Benchmark(Description = "Custom TryRemoveLast x N")]
    public int CustomRemoveLastAll()
    {
        var list = new DoublyLinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddLast(i);

        int removed = 0;
        while (list.TryRemoveLast(out _))
            removed++;

        return removed;
    }

    [Benchmark(Description = "BCL RemoveLast x N")]
    public int BclRemoveLastAll()
    {
        var list = new LinkedList<long>();

        for (int i = 0; i < N; i++)
            list.AddLast(i);

        int removed = 0;
        while (list.Last is not null)
        {
            list.RemoveLast();
            removed++;
        }

        return removed;
    }

    [Benchmark(Description = "Custom ToArray (prefilled)")]
    public int CustomToArray()
    {
        return _customPrefilled.ToArray().Length;
    }

    [Benchmark(Description = "BCL ToArray via CopyTo (prefilled)")]
    public int BclToArray()
    {
        var arr = new long[_bclPrefilled.Count];
        _bclPrefilled.CopyTo(arr, 0);
        return arr.Length;
    }

    [Benchmark(Description = "Custom Find middle (no closure)")]
    public bool CustomFindMiddle()
    {
        long target = _findTarget;
        var node = _customPrefilled.Head;

        while (node is not null)
        {
            if (node.Value == target)
                return true;
            node = node.Next;
        }

        return false;
    }

    [Benchmark(Description = "BCL Find middle")]
    public bool BclFindMiddle()
    {
        return _bclPrefilled.Find(_findTarget) is not null;
    }
}
