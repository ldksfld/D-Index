using System.Diagnostics;
using DIndex.Core.Indexing.LinkedList;
using DIndex.Core.Search;
using DIndex.Core.Storage;
using DIndex.Core.Storage.Entities;

namespace DIndex.Core.Application;

public sealed partial class DataEngine
{
    public long AddRecord(string key, string data, long? id = null)
    {
        if (string.IsNullOrEmpty(key))
            throw new ArgumentException("Ключ не може бути порожнім.", nameof(key));

        long entityId = id ?? Interlocked.Increment(ref _nextId);

        if (id.HasValue && _index.TrySearch(entityId, out _))
            throw new InvalidOperationException($"Запис з Id={entityId} вже існує.");

        unsafe
        {
            Entity entity = default;
            entity.Id = entityId;
            entity.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            entity.SetKey(key);
            entity.SetData(data);
            EntityFlags.SetFlag(ref entity.Flags, EntityFlags.IsActive);
            EntityFlags.SetFlag(ref entity.Flags, EntityFlags.IsIndexed);
            entity.UpdateChecksum();

            int globalIndex = _store.Append(entity);
            _index.Insert(entityId, globalIndex);
        }

        Interlocked.Increment(ref _activeCount);

        if (id.HasValue && id.Value > _nextId)
            Interlocked.Exchange(ref _nextId, id.Value);

        _log.Record(new TransactionEntry(
            OperationType.Insert,
            entityId,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            $"Додано запис Id={entityId}, Key={key[..Math.Min(key.Length, 20)]}"));

        return entityId;
    }

    public bool TryGetById(long id, out SearchResult? result)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            if (!_index.TrySearch(id, out int gi))
            {
                result = null;
                return false;
            }

            var e = _store.Read(gi);

            if (e.IsDeleted)
            {
                result = null;
                return false;
            }

            result = EntityToResult(e, gi);
            return true;
        }
        finally
        {
            Volatile.Write(ref _lastSearchMicroseconds, (long)sw.Elapsed.TotalMicroseconds);
        }
    }

    public bool DeleteRecord(long id)
    {
        if (!_index.TrySearch(id, out int gi))
            return false;

        var e = _store.Read(gi);

        if (e.IsDeleted)
            return false;

        byte[] snapshot = EntityToBytes(in e);

        EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsDeleted);
        EntityFlags.ClearFlag(ref e.Flags, EntityFlags.IsActive);
        e.UpdateChecksum();
        _store.Update(gi, e);

        _index.Delete(id);
        Interlocked.Decrement(ref _activeCount);

        _log.Record(new TransactionEntry(
            OperationType.Delete,
            id,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            $"Видалено Id={id}",
            snapshot));

        return true;
    }

    public bool UpdateRecord(long id, string newData)
    {
        if (!_index.TrySearch(id, out int gi))
            return false;

        var e = _store.Read(gi);

        if (e.IsDeleted)
            return false;

        e.SetData(newData);
        e.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        e.UpdateChecksum();
        _store.Update(gi, e);

        _log.Record(new TransactionEntry(
            OperationType.Update,
            id,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            $"Оновлено Id={id}"));

        return true;
    }

    public SearchResult[] GetActiveRecordsPage(int skip, int take)
    {
        if (skip < 0) skip = 0;
        if (take <= 0) return [];

        int initialCapacity = Math.Min(take, 64);
        var results = new DynamicArray<SearchResult>(initialCapacity);
        int matched = 0;
        bool stop = false;

        _store.ForEach((gi, e) =>
        {
            if (stop || e.IsDeleted)
                return;

            if (matched >= skip)
            {
                results.Add(EntityToResult(e, gi));
                if (results.Count >= take)
                    stop = true;
            }

            matched++;
        });

        return results.ToArray();
    }

    public void ClearAll()
    {
        _index.Clear();
        _store.Reset();
        Interlocked.Exchange(ref _activeCount, 0);
        Interlocked.Exchange(ref _nextId, 0);
        _log.Clear();
    }

    private void DeleteRecordDirect(long id)
    {
        if (!_index.TrySearch(id, out int gi)) return;

        var e = _store.Read(gi);
        if (e.IsDeleted) return;

        EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsDeleted);
        EntityFlags.ClearFlag(ref e.Flags, EntityFlags.IsActive);
        e.UpdateChecksum();
        _store.Update(gi, e);

        _index.Delete(id);
        Interlocked.Decrement(ref _activeCount);
    }

    private unsafe void RestoreRecordDirect(byte[] snapshot)
    {
        Entity e;

        fixed (byte* pSrc = snapshot)
        {
            Buffer.MemoryCopy(pSrc, &e, sizeof(Entity), sizeof(Entity));
        }

        if (_index.TrySearch(e.Id, out int existingGi))
        {
            var existing = _store.Read(existingGi);
            if (!existing.IsDeleted)
                return;
        }

        EntityFlags.ClearFlag(ref e.Flags, EntityFlags.IsDeleted);
        EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsActive);
        EntityFlags.SetFlag(ref e.Flags, EntityFlags.IsIndexed);
        e.UpdateChecksum();

        int globalIndex = _store.Append(e);
        _index.Insert(e.Id, globalIndex);
        Interlocked.Increment(ref _activeCount);

        if (e.Id > _nextId)
            Interlocked.Exchange(ref _nextId, e.Id);
    }
}
