using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class MissingDocumentDto
    {
        public DocumentType document_type { get; set; }
        public ChecklistStatus checklist_status { get; set; }
        public AttestStatus? attest_status { get; set; }
    }

    public class DispatchResultDto
    {
        public Guid shipment_id { get; set; }
        public string shipment_number { get; set; } = string.Empty;
        public bool dispatched { get; set; }
        public ShipmentStatus shipment_status { get; set; }
        public OrderStatus order_status { get; set; }
        public string? ledger_tx_id { get; set; }
        public string message { get; set; } = string.Empty;
        public List<MissingDocumentDto> missing_documents { get; set; } = new();
    }
}
