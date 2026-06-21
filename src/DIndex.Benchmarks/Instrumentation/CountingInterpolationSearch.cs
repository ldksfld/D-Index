namespace DIndex.Benchmarks.Instrumentation;

public sealed class CountingInterpolationSearch
{
    public long Probes { get; private set; }

    public int Search(ReadOnlySpan<long> sortedKeys, long target)
    {
        int low = 0;
        int high = sortedKeys.Length - 1;

        while (low <= high && target >= sortedKeys[low] && target <= sortedKeys[high])
        {
            Probes++;

            long range = sortedKeys[high] - sortedKeys[low];

            if (range == 0)
            {
                return sortedKeys[low] == target ? low : -1;
            }

            int pos = low + (int)(((long)(target - sortedKeys[low]) * (high - low)) / range);

            if (pos < low)
            {
                pos = low;
            }
            if (pos > high)
            {
                pos = high;
            }

            if (sortedKeys[pos] == target)
            {
                return pos;
            }
            else if (sortedKeys[pos] < target)
            {
                low = pos + 1;
            }
            else
            {
                high = pos - 1;
            }
        }

        return -1;
    }

    public void Reset() => Probes = 0;
}
