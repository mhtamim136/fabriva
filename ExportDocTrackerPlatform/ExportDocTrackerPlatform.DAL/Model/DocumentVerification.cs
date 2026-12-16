using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("document_verifications")]
    public class DocumentVerification
    {
        [Key]
        public Guid id { get; set; }

        public Guid document_id { get; set; }

        public Document? Document { get; set; }

        [Required]
        [MaxLength(64)]
        public string hash { get; set; } = string.Empty;

        public VerificationStatus status { get; set; }

        public Guid? verified_by { get; set; }

        public User? VerifiedByUser { get; set; }

        public DateTime verified_at { get; set; }

        public string? ledger_response { get; set; }
    }
}
