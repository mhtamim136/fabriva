using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface ILedgerOutboxRepository
    {
        Task AddAsync(LedgerOutbox item);
        Task<List<LedgerOutbox>> GetDuePendingAsync(DateTime nowUtc, int batchSize = 10);
        Task<List<LedgerOutbox>> GetFailedAsync(int max = 100);
        Task<(List<LedgerOutbox> Items, int TotalCount)> GetPagedFailedAsync(int page, int pageSize);
        Task<List<LedgerOutbox>> GetAllFailedTrackedAsync();
        Task<int> CountFailedAsync(CancellationToken cancellationToken = default);
        Task<bool> HasActiveForEntityAsync(LedgerOutboxEventType eventType, Guid entityId);
        Task<LedgerOutbox?> GetByIdAsync(Guid id);
        Task MarkCompletedForEntityAsync(LedgerOutboxEventType eventType, Guid entityId, DateTime completedAtUtc);
        Task SaveChangesAsync();
    }
}
