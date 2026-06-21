namespace DIndex.Core.Application.Interfaces;

public interface IDataEngine : IRecordOps, ISearchOps, ISnapshotOps, ITransactionOps, IMetrics
{
}
