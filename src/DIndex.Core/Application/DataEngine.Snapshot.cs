using DIndex.Core.Storage.Serialization;

namespace DIndex.Core.Application;

public sealed partial class DataEngine
{
    public bool SaveSnapshot(string filePath, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        return _writer.Write(filePath, _store, progress, ct);
    }

    public (SnapshotInfo info, int corrupted) LoadSnapshot(
        string filePath,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        _log.Clear();
        _index.Clear();

        long maxId = 0;

        var (info, corrupted) = _reader.Load(
            filePath,
            _store,
            (entityId, gi) =>
            {
                _index.Insert(entityId, gi);
                if (entityId > maxId) maxId = entityId;
            },
            progress,
            ct);

        Interlocked.Exchange(ref _activeCount, info.RecordCount);
        Interlocked.Exchange(ref _nextId, maxId);

        return (info, corrupted);
    }
}
