using System.IO.MemoryMappedFiles;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Core.Storage;
using DIndex.Core.Storage.Entities;
using DIndex.Core.Storage.Serialization;

namespace DIndex.Benchmarks;

[Config(typeof(GcModeConfig))]
public class SnapshotIoBenchmark
{
    private PagedMemoryStore _store = null!;
    private BinarySnapshotWriter _writer = null!;
    private BinarySnapshotReader _reader = null!;
    private string _writeFile = null!;
    private string _readSourceFile = null!;
    private string _tempDir = null!;

    [Params(1_000, 100_000, 1_000_000, 4_000_000)]
    public int N;

    [GlobalSetup]
    public void Setup()
    {
        long approxBytes = (long)N * 216;
        long available = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

        if (available > 0 && approxBytes * 3 > available)
        {
            throw new NotSupportedException(
                $"SnapshotIoBenchmark at N={N:N0} needs ~{approxBytes / (1024 * 1024):N0} MB store + IO buffers, " +
                $"only ~{available / (1024 * 1024):N0} MB available. Use --filter for smaller N.");
        }

        _tempDir = Path.Combine(Path.GetTempPath(), $"dindex-snapshot-bench-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        _writer = new BinarySnapshotWriter();
        _reader = new BinarySnapshotReader();
        _store = new PagedMemoryStore();

        var rng = new Random(42);

        for (int i = 0; i < N; i++)
        {
            Entity e = default;
            e.Id = rng.NextInt64(1, long.MaxValue);
            e.SetKey($"k-{i}");
            e.SetData($"d-{i}");
            EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsActive);
            _store.Append(e);
        }

        _writeFile = Path.Combine(_tempDir, "write.didx");
        _readSourceFile = Path.Combine(_tempDir, "source.didx");

        _writer.Write(_readSourceFile, _store);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _store.Dispose();

        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [Benchmark(Baseline = true, Description = "Write .didx via BinarySnapshotWriter (FileStream)")]
    public bool Write_FileStream()
    {
        return _writer.Write(_writeFile, _store);
    }

    [Benchmark(Description = "Read .didx via BinarySnapshotReader (MemoryMappedFile)")]
    public long Read_MemoryMapped()
    {
        using var store = new PagedMemoryStore();
        var (info, _) = _reader.Load(_readSourceFile, store);
        return info.RecordCount;
    }

    [Benchmark(Description = "Read .didx via FileStream + BinaryReader")]
    public long Read_FileStream()
    {
        using var store = new PagedMemoryStore();
        return FileStreamSnapshotReader.Load(_readSourceFile, store);
    }
}

internal static class FileStreamSnapshotReader
{
    private const uint MagicNumber = 0x44494458u;
    private const ushort SupportedVersion = 1;
    private const uint EofMarker = 0xDEADBEEFu;
    private const int BufferSize = 64 * 1024;

    public static long Load(string filePath, PagedMemoryStore store)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize);
        using var br = new BinaryReader(fs);

        var hdrBuf = new byte[24];
        if (br.Read(hdrBuf, 0, 24) < 24)
            throw new EndOfStreamException("Несподіваний кінець .didx (заголовок).");

        _ = br.ReadUInt32();

        using var ms = new MemoryStream(hdrBuf);
        using var hr = new BinaryReader(ms);

        if (hr.ReadUInt32() != MagicNumber)
            throw new InvalidDataException("Невірний Magic Number.");

        if (hr.ReadUInt16() != SupportedVersion)
            throw new NotSupportedException("Непідтримувана версія.");

        _ = hr.ReadUInt16();
        long count = hr.ReadInt64();
        _ = hr.ReadInt64();

        long loaded = 0;

        for (long i = 0; i < count; i++)
        {
            Entity e = ReadEntity(br);
            store.AppendDirect(e);
            loaded++;
        }

        _ = br.ReadUInt32();

        return loaded;
    }

    private static unsafe Entity ReadEntity(BinaryReader br)
    {
        Entity entity;
        var span = new Span<byte>(&entity, MemoryPage.RecordSize);

        if (br.Read(span) < MemoryPage.RecordSize)
            throw new EndOfStreamException("Несподіваний кінець .didx (запис).");

        return entity;
    }
}
