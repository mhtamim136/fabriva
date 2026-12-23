using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class DocumentContentCheckResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public bool RequiresManualReview { get; set; }
        public string? Note { get; set; }
    }

    public interface IDocumentContentValidator
    {
        DocumentContentCheckResult Validate(DocumentType docType, Shipment shipment, string extractedText, decimal otherShipmentsTotal = 0m);
    }
}
