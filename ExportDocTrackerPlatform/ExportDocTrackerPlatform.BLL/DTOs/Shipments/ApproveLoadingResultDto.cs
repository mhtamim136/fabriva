using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class ApproveLoadingResultDto
    {
        public Guid shipment_id { get; set; }
        public string shipment_number { get; set; } = string.Empty;
        public bool loading_approved { get; set; }
        public ShipmentStatus shipment_status { get; set; }
        public DateTime? loading_approved_at { get; set; }
        public string? ledger_tx_id { get; set; }
        public string message { get; set; } = string.Empty;
        public List<MissingDocumentDto> missing_documents { get; set; } = new();
    }
}
