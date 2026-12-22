using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("documents")]
    public class Document
    {
        [Key]
        public Guid id { get; set; }

        public Guid shipment_id { get; set; }

        public Shipment? Shipment { get; set; }

        public DocumentType document_type { get; set; }

        [Required]
        [MaxLength(255)]
        public string file_name { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string file_path { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string file_hash { get; set; } = string.Empty;

        public Guid uploaded_by { get; set; }

        public User? UploadedByUser { get; set; }

        public DateTime uploaded_at { get; set; }

        [MaxLength(200)]
        public string? ledger_tx_id { get; set; }

        [MaxLength(200)]
        public string? attest_tx_id { get; set; }

        public LedgerStatus ledger_status { get; set; } = LedgerStatus.Pending;

        public AttestStatus attest_status { get; set; } = AttestStatus.Pending;

        public Guid? attested_by { get; set; }

        public User? AttestedByUser { get; set; }

        public DateTime? attested_at { get; set; }

        [MaxLength(500)]
        public string? rejection_reason { get; set; }

        [MaxLength(64)]
        public string? data_hash { get; set; }

        public string? canonical_data_json { get; set; }

        public bool is_replaced { get; set; } = false;

        public bool requires_manual_review { get; set; } = false;

        [MaxLength(500)]
        public string? content_check_note { get; set; }

        public ICollection<DocumentVerification> DocumentVerifications { get; set; } = new List<DocumentVerification>();
    }
}
