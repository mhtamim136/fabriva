using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class DocumentMetrics
    {
        public int? QuantityPcs { get; set; }
        public int? Cartons { get; set; }
        public decimal? NetWeightKg { get; set; }
        public decimal? GrossWeightKg { get; set; }
    }

    public class DocumentContentCheckResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public bool RequiresManualReview { get; set; }
        public string? Note { get; set; }
    }

    public record CrossDocMismatch(Guid SiblingDocumentId, DocumentType SiblingDocumentType, string Message);

    public interface IDocumentContentValidator
    {
        DocumentContentCheckResult Validate(DocumentType docType, Shipment shipment, string extractedText, decimal otherShipmentsTotal = 0m);
        DocumentMetrics ExtractMetrics(DocumentType docType, string extractedText);
        List<string> CompareCrossDocumentMetrics(DocumentType docType, DocumentMetrics current, IEnumerable<Document> siblingDocs);
        List<CrossDocMismatch> CompareCrossDocumentMetricsDetailed(DocumentType docType, DocumentMetrics current, IEnumerable<Document> siblingDocs);
    }
}
