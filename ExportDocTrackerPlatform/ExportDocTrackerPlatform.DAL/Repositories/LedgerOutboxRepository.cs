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

        public async Task<List<LedgerOutbox>> GetDuePendingAsync(DateTime nowUtc, int batchSize = 10)
        {
            return await _context.LedgerOutbox
                .Where(o => o.status == LedgerOutboxStatus.Pending
                    && o.retry_count < o.max_retries
                    && o.next_retry_at <= nowUtc)
                .OrderBy(o => o.created_at)
                .Take(batchSize)
                .ToListAsync();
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
