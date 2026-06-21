namespace DIndex.Benchmarks.Instrumentation;

public sealed class CountingAvl
{
    private Node? _root;

    public long Comparisons { get; private set; }
    public long VisitedNodes { get; private set; }
    public long Rotations { get; private set; }

    public void Insert(long key, int storeIndex)
    {
        _root = InsertRec(_root, key, storeIndex);
    }

    public bool TrySearch(long key, out int storeIndex)
    {
        var current = _root;

        while (current is not null)
        {
            Comparisons++;
            VisitedNodes++;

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

    public void Reset()
    {
        Comparisons = 0;
        VisitedNodes = 0;
        Rotations = 0;
    }

    private Node InsertRec(Node? node, long key, int storeIndex)
    {
        if (node is null)
            return new Node(key, storeIndex);

        Comparisons++;
        VisitedNodes++;

        if (key < node.Key)
            node.Left = InsertRec(node.Left, key, storeIndex);
        else if (key > node.Key)
            node.Right = InsertRec(node.Right, key, storeIndex);
        else
        {
            node.StoreIndex = storeIndex;
            return node;
        }

        node.Height = 1 + Math.Max(GetHeight(node.Left), GetHeight(node.Right));
        return Rebalance(node);
    }

    private Node Rebalance(Node node)
    {
        int balance = GetBalance(node);

        if (balance > 1 && node.Left is not null && GetBalance(node.Left) >= 0)
        {
            Rotations++;
            return RotateRight(node);
        }

        if (balance > 1 && node.Left is not null)
        {
            Rotations += 2;
            node.Left = RotateLeft(node.Left);
            return RotateRight(node);
        }

        if (balance < -1 && node.Right is not null && GetBalance(node.Right) <= 0)
        {
            Rotations++;
            return RotateLeft(node);
        }

        if (balance < -1 && node.Right is not null)
        {
            Rotations += 2;
            node.Right = RotateRight(node.Right);
            return RotateLeft(node);
        }

        return node;
    }

    private static Node RotateLeft(Node x)
    {
        Node y = x.Right!;
        Node? t = y.Left;
        y.Left = x;
        x.Right = t;
        x.Height = 1 + Math.Max(GetHeight(x.Left), GetHeight(x.Right));
        y.Height = 1 + Math.Max(GetHeight(y.Left), GetHeight(y.Right));
        return y;
    }

    private static Node RotateRight(Node y)
    {
        Node x = y.Left!;
        Node? t = x.Right;
        x.Right = y;
        y.Left = t;
        y.Height = 1 + Math.Max(GetHeight(y.Left), GetHeight(y.Right));
        x.Height = 1 + Math.Max(GetHeight(x.Left), GetHeight(x.Right));
        return x;
    }

    private static int GetHeight(Node? node) => node?.Height ?? 0;

    private static int GetBalance(Node? node)
        => node is null ? 0 : GetHeight(node.Left) - GetHeight(node.Right);

    private sealed class Node(long key, int storeIndex)
    {
        public long Key = key;
        public int StoreIndex = storeIndex;
        public Node? Left;
        public Node? Right;
        public int Height = 1;
    }
}
