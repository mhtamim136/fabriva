using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class VerifyDocumentResultDto
    {
        public Guid verification_id { get; set; }
        public Guid document_id { get; set; }
        public DocumentType document_type { get; set; }
        public string computed_hash { get; set; } = string.Empty;
        public bool hash_matches { get; set; }
        public bool attested { get; set; }
        public string? attested_by { get; set; }
        public VerificationStatus status { get; set; }
        public string verification_source { get; set; } = string.Empty;
        public string message { get; set; } = string.Empty;
        public DateTime verified_at { get; set; }
    }
}
