using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class ShipmentDocumentDto
    {
        public Guid id { get; set; }
        public Guid shipment_id { get; set; }
        public DocumentType document_type { get; set; }
        public ChecklistStatus status { get; set; }
        public Guid? document_id { get; set; }
    }
}
