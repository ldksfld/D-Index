using DIndex.Core.Application.Interfaces;
using DIndex.Core.Indexing.Bst;
using DIndex.Core.Indexing.LinkedList;
using DIndex.Core.Search;
using DIndex.Core.Storage;
using DIndex.Core.Storage.Entities;
using DIndex.Core.Storage.Serialization;

namespace DIndex.Core.Application;

public sealed partial class DataEngine : IDataEngine, IDisposable
{
    private readonly PagedMemoryStore _store;
    private readonly BinarySearchTree _index;
    private readonly TransactionLog _log;
    private readonly BinarySnapshotWriter _writer;
    private readonly BinarySnapshotReader _reader;

    private long _nextId;
    private long _activeCount;
    private long _lastSearchMicroseconds;

    public DataEngine()
    {
        _store = new PagedMemoryStore();
        _index = new BinarySearchTree();
        _log = new TransactionLog();
        _writer = new BinarySnapshotWriter();
        _reader = new BinarySnapshotReader();
    }

    public int TotalCount => _store.TotalCount;
    public int ActiveCount => (int)Volatile.Read(ref _activeCount);
    public int BstHeight => _index.Height();
    public int PageCount => _store.PageCount;
    public long LastSearchMicroseconds => Volatile.Read(ref _lastSearchMicroseconds);
    public int LogCount => _log.Count;

    private static SearchResult EntityToResult(in Entity e, int gi)
    {
        return new SearchResult(e.Id, e.GetKey(), e.GetData(), e.Timestamp, e.Flags, gi);
    }

    private static unsafe byte[] EntityToBytes(in Entity e)
    {
        var bytes = new byte[sizeof(Entity)];

        fixed (Entity* pSrc = &e)
        fixed (byte* pDst = bytes)
        {
            Buffer.MemoryCopy(pSrc, pDst, bytes.Length, sizeof(Entity));
        }

        return bytes;
    }

    public void Dispose()
    {
        _store.Dispose();
        _index.Dispose();
    }
}
