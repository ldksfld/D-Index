namespace DIndex.Core.Application.Interfaces;

public interface IMetrics
{
    int TotalCount { get; }
    int ActiveCount { get; }
    int BstHeight { get; }
    int PageCount { get; }
    long LastSearchMicroseconds { get; }
    int LogCount { get; }

    (long Timestamp, int Count)[] GetTimeSeries(int maxBuckets = 12);
}
