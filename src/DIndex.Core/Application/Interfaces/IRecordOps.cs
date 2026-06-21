using DIndex.Core.Search;

namespace DIndex.Core.Application.Interfaces;

public interface IRecordOps
{
    long AddRecord(string key, string data, long? id = null);
    bool TryGetById(long id, out SearchResult? result);
    bool DeleteRecord(long id);
    bool UpdateRecord(long id, string newData);
    SearchResult[] GetActiveRecordsPage(int skip, int take);
    void ClearAll();
}
