using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class ShipmentDto
    {
        public Guid id { get; set; }
        public string shipment_number { get; set; } = string.Empty;
        public Guid export_order_id { get; set; }
        public string order_number { get; set; } = string.Empty;
        public string? advising_bank_name { get; set; }
        public string? bl_number { get; set; }
        public string? vessel { get; set; }
        public string? port_of_loading { get; set; }
        public string? port_of_discharge { get; set; }
        public DateTime? etd { get; set; }
        public decimal? shipment_amount { get; set; }
        public DateTime? loading_approved_at { get; set; }
        public Guid? loading_approved_by { get; set; }
        public ShipmentStatus status { get; set; }
        public List<ShipmentDocumentDto> checklist { get; set; } = new();
    }
}
