using System.Diagnostics;
using DIndex.Core.Search;
using DIndex.Core.Storage;

namespace DIndex.Core.Application;

public sealed partial class DataEngine
{
    public SearchResult[] SearchByRange(long minId, long maxId)
    {
        var sw = Stopwatch.StartNew();
        var results = new DynamicArray<SearchResult>(64);

        try
        {
            _index.RangeSearch(minId, maxId, (key, gi) =>
            {
                var e = _store.Read(gi);
                if (!e.IsDeleted)
                    results.Add(EntityToResult(e, gi));
            });
        }
        finally
        {
            Volatile.Write(ref _lastSearchMicroseconds, (long)sw.Elapsed.TotalMicroseconds);
        }

        return results.ToArray();
    }

    public SearchResult[] SearchByKeyPrefix(string prefix)
    {
        if (string.IsNullOrEmpty(prefix))
            throw new ArgumentException("Префікс ключа не може бути порожнім.", nameof(prefix));

        var sw = Stopwatch.StartNew();
        var results = new DynamicArray<SearchResult>(32);

        _store.ForEach((gi, e) =>
        {
            if (e.IsDeleted) return;

            string key = e.GetKey();
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                results.Add(EntityToResult(e, gi));
        });

        Volatile.Write(ref _lastSearchMicroseconds, (long)sw.Elapsed.TotalMicroseconds);
        return results.ToArray();
    }
}
