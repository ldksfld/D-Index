namespace DIndex.Core.Storage;

internal sealed class DynamicArray<T>
{
    private T[] _items;
    private int _count;

    public DynamicArray(int capacity) => _items = new T[capacity];

    public int Count => _count;

    public void Add(T item)
    {
        if (_count == _items.Length)
        {
            var next = new T[_items.Length * 2];
            _items.AsSpan(0, _count).CopyTo(next);
            _items = next;
        }
        _items[_count++] = item;
    }

    public T[] ToArray()
    {
        var result = new T[_count];
        _items.AsSpan(0, _count).CopyTo(result);
        return result;
    }
}
