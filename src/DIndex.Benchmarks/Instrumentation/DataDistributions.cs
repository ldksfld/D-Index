namespace DIndex.Benchmarks.Instrumentation;

public enum InsertionScenario
{
    Random,
    Sorted
}

public enum SortDistribution
{
    Random,
    AlreadySorted,
    ReverseSorted,
    NearSorted,
    ManyDuplicates
}

public enum SearchDistribution
{
    Uniform,
    Clustered
}

public static class DataDistributions
{
    private const int FixedSeed = 42;

    public static long[] BuildInsertionKeys(int count, InsertionScenario scenario)
    {
        var keys = new long[count];

        if (scenario == InsertionScenario.Sorted)
        {
            for (int i = 0; i < count; i++)
            {
                keys[i] = i + 1;
            }
            return keys;
        }

        var rng = new Random(FixedSeed);
        for (int i = 0; i < count; i++)
        {
            keys[i] = rng.NextInt64(1, long.MaxValue);
        }
        return keys;
    }

    public static long[] BuildSortArray(int count, SortDistribution distribution)
    {
        return distribution switch
        {
            SortDistribution.Random => BuildRandomArray(count),
            SortDistribution.AlreadySorted => BuildAscendingArray(count),
            SortDistribution.ReverseSorted => BuildDescendingArray(count),
            SortDistribution.NearSorted => BuildNearSortedArray(count),
            SortDistribution.ManyDuplicates => BuildDuplicateArray(count),
            _ => BuildRandomArray(count),
        };
    }

    public static long[] BuildSortedSearchKeys(int count, SearchDistribution distribution)
    {
        var keys = new long[count];

        if (distribution == SearchDistribution.Uniform)
        {
            for (int i = 0; i < count; i++)
            {
                keys[i] = (long)i * 1000;
            }
            return keys;
        }

        for (int i = 0; i < count; i++)
        {
            keys[i] = (long)i * i + 1;
        }
        return keys;
    }

    public static long PickExistingTarget(long[] keys, int index)
    {
        return keys[index % keys.Length];
    }

    private static long[] BuildRandomArray(int count)
    {
        var rng = new Random(FixedSeed);
        var data = new long[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = rng.NextInt64();
        }
        return data;
    }

    private static long[] BuildAscendingArray(int count)
    {
        var data = new long[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = i;
        }
        return data;
    }

    private static long[] BuildDescendingArray(int count)
    {
        var data = new long[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = count - i;
        }
        return data;
    }

    private static long[] BuildNearSortedArray(int count)
    {
        var data = BuildAscendingArray(count);
        var rng = new Random(FixedSeed);
        int swaps = Math.Max(1, count / 20);
        for (int s = 0; s < swaps; s++)
        {
            int i = rng.Next(count);
            int j = rng.Next(count);
            (data[i], data[j]) = (data[j], data[i]);
        }
        return data;
    }

    private static long[] BuildDuplicateArray(int count)
    {
        var rng = new Random(FixedSeed);
        var data = new long[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = rng.Next(0, 16);
        }
        return data;
    }
}
