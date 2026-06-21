namespace DIndex.Benchmarks.Instrumentation;

public sealed class CountingBst
{
    private Node? _root;

    public long Comparisons { get; private set; }
    public long VisitedNodes { get; private set; }

    public void Insert(long key, int storeIndex)
    {
        if (_root is null)
        {
            _root = new Node(key, storeIndex);
            return;
        }

        var current = _root;
        while (true)
        {
            Comparisons++;
            VisitedNodes++;

            if (key < current.Key)
            {
                if (current.Left is null)
                {
                    current.Left = new Node(key, storeIndex);
                    return;
                }
                current = current.Left;
            }
            else if (key > current.Key)
            {
                if (current.Right is null)
                {
                    current.Right = new Node(key, storeIndex);
                    return;
                }
                current = current.Right;
            }
            else
            {
                current.StoreIndex = storeIndex;
                return;
            }
        }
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
    }

    private sealed class Node(long key, int storeIndex)
    {
        public long Key = key;
        public int StoreIndex = storeIndex;
        public Node? Left;
        public Node? Right;
    }
}
