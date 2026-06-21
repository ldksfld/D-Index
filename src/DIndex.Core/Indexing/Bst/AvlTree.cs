using System.Runtime.CompilerServices;

namespace DIndex.Core.Indexing.Bst;

public sealed class AvlTree : IDisposable
{
    private AvlNode? _root;
    private int _count;
    private readonly ReaderWriterLockSlim _lock = new();

    public int Count => _count;

    public void Insert(long key, int storeIndex)
    {
        _lock.EnterWriteLock();
        try
        {
            bool inserted = false;
            _root = InsertRec(_root, key, storeIndex, ref inserted);
            if (inserted)
                _count++;
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public bool TrySearch(long key, out int storeIndex)
    {
        _lock.EnterReadLock();
        try
        {
            AvlNode? current = _root;
            while (current is not null)
            {
                if (key == current.Key)
                {
                    storeIndex = current.StoreIndex;
                    return true;
                }
                current = key < current.Key ? current.Left : current.Right;
            }

            storeIndex = -1;
            return false;
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public int Height()
    {
        _lock.EnterReadLock();
        try
        {
            return GetHeight(_root);
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public void Clear()
    {
        _lock.EnterWriteLock();
        try
        {
            try
            {
                ClearRec(_root);
            }
            catch (InsufficientExecutionStackException)
            {
            }

            _root = null;
            _count = 0;
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    private static AvlNode InsertRec(AvlNode? node, long key, int storeIndex, ref bool inserted)
    {
        if (node is null)
        {
            inserted = true;
            return new AvlNode(key, storeIndex);
        }

        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (key < node.Key)
            node.Left = InsertRec(node.Left, key, storeIndex, ref inserted);
        else if (key > node.Key)
            node.Right = InsertRec(node.Right, key, storeIndex, ref inserted);
        else
        {
            node.StoreIndex = storeIndex;
            return node;
        }

        node.Height = 1 + Math.Max(GetHeight(node.Left), GetHeight(node.Right));
        return Rebalance(node);
    }

    private static AvlNode Rebalance(AvlNode node)
    {
        int balance = GetBalance(node);

        if (balance > 1 && node.Left is not null && GetBalance(node.Left) >= 0)
            return RotateRight(node);

        if (balance > 1 && node.Left is not null)
        {
            node.Left = RotateLeft(node.Left);
            return RotateRight(node);
        }

        if (balance < -1 && node.Right is not null && GetBalance(node.Right) <= 0)
            return RotateLeft(node);

        if (balance < -1 && node.Right is not null)
        {
            node.Right = RotateRight(node.Right);
            return RotateLeft(node);
        }

        return node;
    }

    private static AvlNode RotateLeft(AvlNode x)
    {
        AvlNode y = x.Right!;
        AvlNode? t = y.Left;

        y.Left = x;
        x.Right = t;

        x.Height = 1 + Math.Max(GetHeight(x.Left), GetHeight(x.Right));
        y.Height = 1 + Math.Max(GetHeight(y.Left), GetHeight(y.Right));

        return y;
    }

    private static AvlNode RotateRight(AvlNode y)
    {
        AvlNode x = y.Left!;
        AvlNode? t = x.Right;

        x.Right = y;
        y.Left = t;

        y.Height = 1 + Math.Max(GetHeight(y.Left), GetHeight(y.Right));
        x.Height = 1 + Math.Max(GetHeight(x.Left), GetHeight(x.Right));

        return x;
    }

    private static int GetHeight(AvlNode? node) => node?.Height ?? 0;

    private static int GetBalance(AvlNode? node)
        => node is null ? 0 : GetHeight(node.Left) - GetHeight(node.Right);

    private static void ClearRec(AvlNode? node)
    {
        if (node is null) return;
        RuntimeHelpers.EnsureSufficientExecutionStack();
        ClearRec(node.Left);
        ClearRec(node.Right);
        node.Left = null;
        node.Right = null;
    }

    public void Dispose() => _lock.Dispose();
}
