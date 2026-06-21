using DIndex.Core.Indexing.Bst;

namespace DIndex.Core.Tests;

public sealed class AvlTreeTests : IDisposable
{
    private readonly AvlTree _tree = new();

    [Fact]
    public void Insert_SortedKeys_HeightStaysLogarithmic()
    {
        for (int i = 1; i <= 1024; i++)
            _tree.Insert(i, i);

        int height = _tree.Height();

        Assert.InRange(height, 1, 16);
        Assert.Equal(1024, _tree.Count);
    }

    [Fact]
    public void Search_AfterInsert_ReturnsCorrectStoreIndex()
    {
        _tree.Insert(42L, 7);

        Assert.True(_tree.TrySearch(42L, out int idx));
        Assert.Equal(7, idx);
    }

    [Fact]
    public void Search_NotExisting_ReturnsFalse()
    {
        _tree.Insert(10L, 0);

        Assert.False(_tree.TrySearch(999L, out _));
    }

    [Fact]
    public void Insert_DuplicateKey_UpdatesStoreIndex()
    {
        _tree.Insert(5L, 0);
        _tree.Insert(5L, 99);

        Assert.True(_tree.TrySearch(5L, out int idx));
        Assert.Equal(99, idx);
        Assert.Equal(1, _tree.Count);
    }

    [Fact]
    public void Insert10000RandomKeys_AllAreFound()
    {
        var rng = new Random(42);
        var keys = new long[10_000];

        for (int i = 0; i < 10_000; i++)
        {
            keys[i] = rng.NextInt64(1, long.MaxValue);
            _tree.Insert(keys[i], i);
        }

        for (int i = 0; i < 10_000; i++)
        {
            Assert.True(_tree.TrySearch(keys[i], out _), $"Ключ {keys[i]} не знайдено");
        }
    }

    [Fact]
    public void Clear_AfterInserts_ResetsCount()
    {
        for (int i = 0; i < 100; i++)
            _tree.Insert(i, i);

        _tree.Clear();

        Assert.Equal(0, _tree.Count);
        Assert.False(_tree.TrySearch(50L, out _));
    }

    public void Dispose() => _tree.Dispose();
}
