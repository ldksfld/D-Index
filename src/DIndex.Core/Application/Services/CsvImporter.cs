using DIndex.Core.Application.Interfaces;
using DIndex.Core.Search;

namespace DIndex.Core.Application.Services;

public static class CsvImporter
{
    public static async Task<(int imported, int skipped, bool cancelled)> ImportAsync(
        IDataEngine engine,
        string filePath,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var records = StreamRecords(filePath, ct, out bool cancelledRead, out int valid);

            if (cancelledRead)
                return (0, 0, true);

            var sortSpan = records.AsSpan(0, valid);
            QuickSorter.Sort(sortSpan, (a, b) => a.Id.CompareTo(b.Id));

            int imported = 0;
            int skipped = 0;
            int batchSize = Math.Max(1, valid / 100);

            for (int i = 0; i < valid; i++)
            {
                if (ct.IsCancellationRequested)
                    return (imported, skipped, true);

                var r = records[i];

                try
                {
                    engine.AddRecord(r.Key, r.Data, r.Id);
                    imported++;
                }
                catch (InvalidOperationException)
                {
                    skipped++;
                }
                catch (ArgumentException)
                {
                    skipped++;
                }

                if ((i + 1) % batchSize == 0)
                    progress?.Report((int)((long)(i + 1) * 100 / valid));
            }

            progress?.Report(100);
            return (imported, skipped, false);
        });
    }

    private static CsvRecord[] StreamRecords(string filePath, CancellationToken ct, out bool cancelled, out int valid)
    {
        cancelled = false;
        valid = 0;

        var records = new CsvRecord[1024];
        using var reader = new StreamReader(filePath);
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            if (ct.IsCancellationRequested)
            {
                cancelled = true;
                return [];
            }

            if (string.IsNullOrWhiteSpace(line))
                continue;

            var parts = line.Split(';');

            if (parts.Length < 3)
                continue;

            if (!long.TryParse(parts[0].Trim(), out long id))
                continue;

            if (valid == records.Length)
            {
                var next = new CsvRecord[records.Length * 2];
                records.AsSpan(0, valid).CopyTo(next);
                records = next;
            }

            records[valid++] = new CsvRecord(id, parts[1].Trim(), parts[2].Trim());
        }

        return records;
    }

    public static string[] Preview(string filePath, int maxLines = 10)
    {
        var lines = new string[maxLines];

        using var reader = new StreamReader(filePath);

        for (int i = 0; i < maxLines; i++)
        {
            string? line = reader.ReadLine();

            if (line is null)
                break;

            lines[i] = line;
        }

        return lines;
    }

    private readonly record struct CsvRecord(long Id, string Key, string Data);
}
