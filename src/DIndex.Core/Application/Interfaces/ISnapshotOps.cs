using DIndex.Core.Storage.Serialization;

namespace DIndex.Core.Application.Interfaces;

public interface ISnapshotOps
{
    bool SaveSnapshot(string filePath, IProgress<int>? progress = null, CancellationToken ct = default);

    (SnapshotInfo info, int corrupted) LoadSnapshot(
        string filePath,
        IProgress<int>? progress = null,
        CancellationToken ct = default);
}
