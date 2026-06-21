namespace DIndex.Benchmarks.Instrumentation;

public sealed class CountingBinarySearch
{
    public long Probes { get; private set; }

    public int Search(ReadOnlySpan<long> sortedKeys, long target)
    {
        int low = 0;
        int high = sortedKeys.Length - 1;

        while (low <= high)
        {
            Probes++;

            int mid = low + ((high - low) >> 1);
            long midKey = sortedKeys[mid];

            if (midKey == target)
            {
                return mid;
            }
            if (midKey < target)
            {
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return -1;
    }

    public void Reset() => Probes = 0;
}
