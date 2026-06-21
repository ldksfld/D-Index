namespace DIndex.Core.Indexing.Bst;

public sealed class AvlNode
{
    public long Key;
    public int StoreIndex;
    public AvlNode? Left;
    public AvlNode? Right;
    public int Height = 1;

    public AvlNode(long key, int storeIndex)
    {
        Key = key;
        StoreIndex = storeIndex;
    }
}
