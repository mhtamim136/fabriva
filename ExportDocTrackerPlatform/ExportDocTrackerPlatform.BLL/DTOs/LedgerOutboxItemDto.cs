using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs
{
    public class LedgerOutboxItemDto
    {
        public Guid id { get; set; }
        public long sequence_number { get; set; }
        public Guid aggregate_id { get; set; }
        public LedgerOutboxEventType event_type { get; set; }
        public Guid entity_id { get; set; }
        public LedgerOutboxStatus status { get; set; }
        public int retry_count { get; set; }
        public int max_retries { get; set; }
        public DateTime next_retry_at { get; set; }
        public DateTime created_at { get; set; }
        public string? last_error { get; set; }
    }
}
