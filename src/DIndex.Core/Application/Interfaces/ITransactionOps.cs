using DIndex.Core.Indexing.LinkedList;

namespace DIndex.Core.Application.Interfaces;

public interface ITransactionOps
{
    bool CanUndo { get; }
    bool CanRedo { get; }
    TransactionEntry? Undo();
    TransactionEntry? Redo();
    TransactionEntry[] GetTransactionLog();
    void ClearTransactionLog();
}
