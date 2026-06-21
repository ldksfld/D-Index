namespace DIndex.Benchmarks.Instrumentation;

public sealed class CountingComparer<T>(Comparison<T> inner)
{
    public long Comparisons { get; private set; }

    public int Compare(T a, T b)
    {
        Comparisons++;
        return inner(a, b);
    }

    public Comparison<T> AsComparison() => Compare;

    public void Reset() => Comparisons = 0;
}
