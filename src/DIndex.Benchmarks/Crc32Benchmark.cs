using System.Runtime.Intrinsics.X86;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using DIndex.Benchmarks.Configs;
using DIndex.Core.Storage.Entities;
using DIndex.Core.Storage.Serialization;

namespace DIndex.Benchmarks;

[Config(typeof(DefaultJobConfig))]
public class Crc32Benchmark
{
    private byte[] _payload = null!;
    private Entity _sampleEntity;
    private readonly System.IO.Hashing.Crc32 _hasher = new();

    [Params(1_024, 16_384, 65_536, 1_048_576)]
    public int N;

    [GlobalSetup]
    public void Setup()
    {
        _payload = new byte[N];
        var rng = new Random(42);
        rng.NextBytes(_payload);

        _sampleEntity = default;
        _sampleEntity.Id = 12345;
        _sampleEntity.SetKey("benchmark-key");
        _sampleEntity.SetData("benchmark-payload-data");
        EntityFlags.SetFlag(ref _sampleEntity.Flags, EntityFlags.IsActive);
    }

    [Benchmark(Baseline = true, Description = "Custom table-based Crc32 (zlib polynomial)")]
    public uint TableCrc32()
    {
        return Crc32.Compute(_payload);
    }

    [Benchmark(Description = "System.IO.Hashing.Crc32 (BCL, zlib polynomial)")]
    public uint BclCrc32()
    {
        _hasher.Reset();
        _hasher.Append(_payload);
        Span<byte> hash = stackalloc byte[4];
        _hasher.GetHashAndReset(hash);
        return BitConverter.ToUInt32(hash);
    }

    [Benchmark(Description = "Sse4.2 hardware CRC32C (Castagnoli polynomial)")]
    public uint HardwareCrc32C()
    {
        if (!Sse42.IsSupported)
            return 0;

        uint crc = 0xFFFF_FFFFu;
        int i = 0;
        ReadOnlySpan<byte> data = _payload;

        if (Sse42.X64.IsSupported)
        {
            ReadOnlySpan<ulong> longs = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ulong>(data);

            for (int li = 0; li < longs.Length; li++)
                crc = (uint)Sse42.X64.Crc32((ulong)crc, longs[li]);

            i = longs.Length * 8;
        }

        for (; i < data.Length; i++)
            crc = Sse42.Crc32(crc, data[i]);

        return crc ^ 0xFFFF_FFFFu;
    }

    private const int EntityBatch = 1024;

    [Benchmark(Description = "1024 Entity writes: no checksum (baseline)")]
    public long EntityWrite_NoChecksum()
    {
        long acc = 0;
        Entity copy = _sampleEntity;

        for (int i = 0; i < EntityBatch; i++)
        {
            copy.Checksum = 0;
            acc ^= copy.Checksum + copy.Id;
        }

        return acc;
    }

    [Benchmark(Description = "1024 Entity writes: with table Crc32 checksum")]
    public long EntityWrite_WithChecksum()
    {
        long acc = 0;
        Entity copy = _sampleEntity;

        for (int i = 0; i < EntityBatch; i++)
        {
            copy.UpdateChecksum();
            acc ^= copy.Checksum + copy.Id;
        }

        return acc;
    }
}
