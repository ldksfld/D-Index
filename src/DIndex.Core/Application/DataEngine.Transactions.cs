using DIndex.Core.Indexing.LinkedList;

namespace DIndex.Core.Application;

public sealed partial class DataEngine
{
    public bool CanUndo => _log.CanUndo;
    public bool CanRedo => _log.CanRedo;

    public TransactionEntry? Undo()
    {
        var peek = _log.PeekLast();
        if (peek is null) return null;

        byte[]? snapshotForRedo = null;

        if (peek.Type == OperationType.Insert && _index.TrySearch(peek.EntityId, out int gi))
        {
            var e = _store.Read(gi);
            if (!e.IsDeleted)
                snapshotForRedo = EntityToBytes(in e);
        }

        var entry = _log.Undo();
        if (entry is null) return null;

        if (snapshotForRedo is not null)
            _log.AttachSnapshotToLastUndone(snapshotForRedo);

        switch (entry.Type)
        {
            case OperationType.Insert:
                DeleteRecordDirect(entry.EntityId);
                break;

            case OperationType.Delete:
                if (entry.EntitySnapshot is not null)
                    RestoreRecordDirect(entry.EntitySnapshot);
                break;
        }

        return entry;
    }

    public TransactionEntry? Redo()
    {
        var entry = _log.Redo();
        if (entry is null) return null;

        switch (entry.Type)
        {
            case OperationType.Insert:
                if (entry.EntitySnapshot is not null)
                    RestoreRecordDirect(entry.EntitySnapshot);
                break;

            case OperationType.Delete:
                DeleteRecordDirect(entry.EntityId);
                break;
        }

        return entry;
    }

    public TransactionEntry[] GetTransactionLog() => _log.GetAllDescending();

    public void ClearTransactionLog() => _log.Clear();
}
