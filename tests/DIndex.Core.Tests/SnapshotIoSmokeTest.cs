using System.IO;
using DIndex.Benchmarks;
using DIndex.Core.Storage;
using DIndex.Core.Storage.Entities;
using DIndex.Core.Storage.Serialization;

namespace DIndex.Core.Tests;

public sealed class SnapshotIoSmokeTest
{
    [Fact]
    public void FileStreamSnapshotReader_ReadsSameDataAsMmfReader()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"dindex-smoke-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string filePath = Path.Combine(tempDir, "test.didx");

        try
        {
            using var sourceStore = new PagedMemoryStore();

            for (int i = 0; i < 50; i++)
            {
                Entity e = default;
                e.Id = i + 1;
                e.SetKey($"k-{i}");
                e.SetData($"d-{i}");
                EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsActive);
                sourceStore.Append(e);
            }

            var writer = new BinarySnapshotWriter();
            Assert.True(writer.Write(filePath, sourceStore));
            Assert.True(File.Exists(filePath));
            Assert.True(new FileInfo(filePath).Length > 0);

            var mmfReader = new BinarySnapshotReader();
            using var mmfStore = new PagedMemoryStore();
            var (mmfInfo, mmfCorrupt) = mmfReader.Load(filePath, mmfStore);

            Assert.Equal(50, mmfInfo.RecordCount);
            Assert.Equal(0, mmfCorrupt);
            Assert.Equal(50, mmfStore.TotalCount);

            using var fsStore = new PagedMemoryStore();
            long fsLoaded = FileStreamSnapshotReader.Load(filePath, fsStore);

            Assert.Equal(50, fsLoaded);
            Assert.Equal(50, fsStore.TotalCount);

            for (int i = 0; i < 50; i++)
            {
                var fromMmf = mmfStore.Read(i);
                var fromFs = fsStore.Read(i);
                Assert.Equal(fromMmf.Id, fromFs.Id);
                Assert.Equal(fromMmf.GetKey(), fromFs.GetKey());
                Assert.Equal(fromMmf.GetData(), fromFs.GetData());
            }
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
