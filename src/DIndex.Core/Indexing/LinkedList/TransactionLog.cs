namespace DIndex.Core.Indexing.LinkedList;

public sealed class TransactionLog
{
    private const int MaxCapacity = 100;

    private readonly object _lock = new();
    private readonly DoublyLinkedList<TransactionEntry> _log = new();
    private readonly DoublyLinkedList<TransactionEntry> _redoStack = new();

    public int Count
    {
        get
        {
            lock (_lock)
                return _log.Count;
        }
    }

    public bool CanUndo
    {
        get
        {
            lock (_lock)
                return _log.Count > 0;
        }
    }

    public bool CanRedo
    {
        get
        {
            lock (_lock)
                return _redoStack.Count > 0;
        }
    }

    public void Record(TransactionEntry entry)
    {
        lock (_lock)
        {
            if (_log.Count >= MaxCapacity)
                _log.TryRemoveFirst(out _);

            _log.AddLast(entry);
            _redoStack.Clear();
        }
    }

    public TransactionEntry? PeekLast()
    {
        lock (_lock)
        {
            return _log.Tail?.Value;
        }
    }

    public TransactionEntry? Undo()
    {
        lock (_lock)
        {
            if (!_log.TryRemoveLast(out var entry))
                return null;

            _redoStack.AddLast(entry);
            return entry;
        }
    }

    public void AttachSnapshotToLastUndone(byte[] snapshot)
    {
        lock (_lock)
        {
            if (_redoStack.Tail is null)
                return;

            var existing = _redoStack.Tail.Value;
            _redoStack.TryRemoveLast(out _);
            _redoStack.AddLast(existing with { EntitySnapshot = snapshot });
        }
    }

    public TransactionEntry? Redo()
    {
        lock (_lock)
        {
            if (!_redoStack.TryRemoveLast(out var entry))
                return null;

            if (_log.Count >= MaxCapacity)
                _log.TryRemoveFirst(out _);

            _log.AddLast(entry);
            return entry;
        }
    }

    public TransactionEntry[] GetAllDescending()
    {
        lock (_lock)
        {
            return _log.ToArrayReversed();
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _log.Clear();
            _redoStack.Clear();
        }
    }
}
