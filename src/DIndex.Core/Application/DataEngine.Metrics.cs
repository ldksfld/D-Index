namespace DIndex.Core.Application;

public sealed partial class DataEngine
{
    public (long Timestamp, int Count)[] GetTimeSeries(int maxBuckets = 12)
    {
        if (_store.TotalCount == 0)
            return [];

        long minTs = long.MaxValue;
        long maxTs = long.MinValue;

        _store.ForEach((_, e) =>
        {
            if (e.IsDeleted) return;
            if (e.Timestamp < minTs) minTs = e.Timestamp;
            if (e.Timestamp > maxTs) maxTs = e.Timestamp;
        });

        if (minTs == long.MaxValue)
            return [];

        long range = maxTs - minTs;
        int buckets = range == 0 ? 1 : maxBuckets;
        long bucketSize = range == 0 ? 1 : (range / buckets) + 1;
        var counts = new int[buckets];

        _store.ForEach((_, e) =>
        {
            if (e.IsDeleted) return;
            int bi = (int)Math.Min((e.Timestamp - minTs) / bucketSize, buckets - 1);
            counts[bi]++;
        });

        var result = new (long Timestamp, int Count)[buckets];
        for (int i = 0; i < buckets; i++)
            result[i] = (minTs + i * bucketSize, counts[i]);

        return result;
    }
}
