using DIndex.Core.Search;

namespace DIndex.Core.Application.Interfaces;

public interface ISearchOps
{
    SearchResult[] SearchByRange(long minId, long maxId);
    SearchResult[] SearchByKeyPrefix(string prefix);
}
