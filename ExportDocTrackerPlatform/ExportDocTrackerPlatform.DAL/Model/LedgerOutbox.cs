using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("ledger_outbox")]
    public class LedgerOutbox
    {
        [Key]
        public Guid id { get; set; }

        public long sequence_number { get; set; }

        [Required]
        public Guid aggregate_id { get; set; }

        [Required]
        public LedgerOutboxEventType event_type { get; set; }

        [Required]
        public Guid entity_id { get; set; }

        [Required]
        [MaxLength(4000)]
        public string payload_json { get; set; } = string.Empty;

        public LedgerOutboxStatus status { get; set; } = LedgerOutboxStatus.Pending;

        public int retry_count { get; set; }

        public int max_retries { get; set; } = 8;

        public DateTime next_retry_at { get; set; } = DateTime.UtcNow;

        public DateTime created_at { get; set; } = DateTime.UtcNow;

        public DateTime? completed_at { get; set; }

        [MaxLength(1000)]
        public string? last_error { get; set; }
    }
}
