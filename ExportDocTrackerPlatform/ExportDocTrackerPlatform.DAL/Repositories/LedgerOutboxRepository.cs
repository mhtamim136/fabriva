using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class LedgerOutboxRepository : ILedgerOutboxRepository
    {
        private readonly AppDbContext _context;

        public LedgerOutboxRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(LedgerOutbox item)
        {
            await _context.LedgerOutbox.AddAsync(item);
        }

        public async Task<LedgerOutbox?> GetByIdAsync(Guid id)
        {
            return await _context.LedgerOutbox.FirstOrDefaultAsync(o => o.id == id);
        }

        public async Task<List<LedgerOutbox>> GetFailedAsync(int max = 100)
        {
            return await _context.LedgerOutbox
                .AsNoTracking()
                .Where(o => o.status == LedgerOutboxStatus.Failed)
                .OrderBy(o => o.sequence_number)
                .Take(max)
                .ToListAsync();
        }

        public async Task<(List<LedgerOutbox> Items, int TotalCount)> GetPagedFailedAsync(int page, int pageSize)
        {
            var query = _context.LedgerOutbox
                .AsNoTracking()
                .Where(o => o.status == LedgerOutboxStatus.Failed)
                .OrderBy(o => o.sequence_number);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        public async Task<List<LedgerOutbox>> GetAllFailedTrackedAsync()
        {
            return await _context.LedgerOutbox
                .Where(o => o.status == LedgerOutboxStatus.Failed)
                .OrderBy(o => o.sequence_number)
                .ToListAsync();
        }

        public async Task<int> CountFailedAsync(CancellationToken cancellationToken = default)
        {
            return await _context.LedgerOutbox
                .CountAsync(o => o.status == LedgerOutboxStatus.Failed, cancellationToken);
        }

        public async Task<List<LedgerOutbox>> GetDuePendingAsync(DateTime nowUtc, int batchSize = 10)
        {
            // Head-of-line blocking per aggregate_id: only pick an event if no earlier sequence for that aggregate is still unfinished.
            var candidates = await _context.LedgerOutbox
                .Where(o => o.status == LedgerOutboxStatus.Pending
                    && o.retry_count < o.max_retries
                    && o.next_retry_at <= nowUtc)
                .OrderBy(o => o.sequence_number)
                .Take(batchSize * 3)
                .ToListAsync();

            var result = new List<LedgerOutbox>();
            var blockedAggregates = new HashSet<Guid>();

            foreach (var item in candidates)
            {
                if (result.Count >= batchSize)
                {
                    break;
                }

                if (blockedAggregates.Contains(item.aggregate_id))
                {
                    continue;
                }

                var hasEarlierUnfinished = await _context.LedgerOutbox.AnyAsync(prev =>
                    prev.aggregate_id == item.aggregate_id
                    && prev.sequence_number < item.sequence_number
                    && prev.status != LedgerOutboxStatus.Completed);

                if (hasEarlierUnfinished)
                {
                    blockedAggregates.Add(item.aggregate_id);
                    continue;
                }

                result.Add(item);
                // Only process one event per aggregate per batch so ordering stays deterministic even on retry backoff.
                blockedAggregates.Add(item.aggregate_id);
            }

            return result;
        }

        public async Task<bool> HasActiveForEntityAsync(LedgerOutboxEventType eventType, Guid entityId)
        {
            return await _context.LedgerOutbox
                .AnyAsync(o => o.event_type == eventType
                    && o.entity_id == entityId
                    && (o.status == LedgerOutboxStatus.Pending || o.status == LedgerOutboxStatus.Processing));
        }

        public async Task MarkCompletedForEntityAsync(LedgerOutboxEventType eventType, Guid entityId, DateTime completedAtUtc)
        {
            var items = await _context.LedgerOutbox
                .Where(o => o.event_type == eventType
                    && o.entity_id == entityId
                    && o.status != LedgerOutboxStatus.Completed)
                .ToListAsync();

            foreach (var item in items)
            {
                item.status = LedgerOutboxStatus.Completed;
                item.completed_at = completedAtUtc;
                item.last_error = null;
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
