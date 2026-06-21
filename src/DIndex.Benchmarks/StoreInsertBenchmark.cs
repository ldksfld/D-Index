using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Core.Application;
using DIndex.Core.Storage;
using DIndex.Core.Storage.Entities;

namespace DIndex.Benchmarks;

[Config(typeof(GcModeConfig))]
public class StoreInsertBenchmark
{
    private string[] _stringKeys = null!;
    private string[] _stringPayloads = null!;
    private Entity[] _entities = null!;

    [Params(100_000, 1_000_000, 4_000_000)]
    public int N;

    [GlobalSetup]
    public void Setup()
    {
        long approxBytes = (long)N * 280;
        long available = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

        if (available > 0 && approxBytes * 2 > available)
        {
            throw new NotSupportedException(
                $"StoreInsertBenchmark at N={N:N0} needs ~{approxBytes / (1024 * 1024):N0} MB peak, " +
                $"only ~{available / (1024 * 1024):N0} MB available. Use --filter for smaller N.");
        }

        var rng = new Random(42);
        _stringKeys = new string[N];
        _stringPayloads = new string[N];
        _entities = new Entity[N];

        for (int i = 0; i < N; i++)
        {
            long id = rng.NextInt64(1, long.MaxValue);
            _stringKeys[i] = $"k-{id:X}";
            _stringPayloads[i] = $"d-{id}";

            Entity e = default;
            e.Id = id;
            e.SetKey(_stringKeys[i]);
            e.SetData(_stringPayloads[i]);
            EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsActive);
            _entities[i] = e;
        }
    }

    [Benchmark(Baseline = true, Description = "PagedMemoryStore.Append (custom store, locked)")]
    public int PagedStoreAppend()
    {
        using var store = new PagedMemoryStore();

        for (int i = 0; i < N; i++)
            store.Append(_entities[i]);

        return store.TotalCount;
    }

    [Benchmark(Description = "DataEngine.AddRecord (engine + BST + log)")]
    public int DataEngineAddRecord()
    {
        using var engine = new DataEngine();

        for (int i = 0; i < N; i++)
            engine.AddRecord(_stringKeys[i], _stringPayloads[i]);

        return engine.ActiveCount;
    }

    [Benchmark(Description = "List<Entity>.Add (BCL, reallocations)")]
    public int ListAdd()
    {
        var list = new List<Entity>();

        for (int i = 0; i < N; i++)
            list.Add(_entities[i]);

        return list.Count;
    }

    [Benchmark(Description = "Entity[] preallocated (best-case baseline)")]
    public int PreallocatedArray()
    {
        var arr = new Entity[N];

        for (int i = 0; i < N; i++)
            arr[i] = _entities[i];

        return arr.Length;
    }
}
