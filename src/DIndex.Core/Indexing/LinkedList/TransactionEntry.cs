namespace DIndex.Core.Indexing.LinkedList;

public sealed record TransactionEntry(
    OperationType Type,
    long EntityId,
    long Timestamp,
    string Description,
    byte[]? EntitySnapshot = null);
