using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class DocumentVerificationDto
    {
        public Guid id { get; set; }
        public Guid document_id { get; set; }
        public string hash { get; set; } = string.Empty;
        public VerificationStatus status { get; set; }
        public Guid? verified_by { get; set; }
        public DateTime verified_at { get; set; }
        public string? ledger_response { get; set; }
    }
}
