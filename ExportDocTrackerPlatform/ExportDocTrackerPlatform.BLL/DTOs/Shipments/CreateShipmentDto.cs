using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class CreateShipmentDto
    {
        [Required(ErrorMessage = "Shipment number is required")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Shipment number must be between 3 and 50 characters")]
        [RegularExpression(@".*\S.*", ErrorMessage = "Shipment number cannot be whitespace only")]
        public string shipment_number { get; set; } = string.Empty;

        [Required(ErrorMessage = "Export order ID is required")]
        public Guid? export_order_id { get; set; }

        [MaxLength(50, ErrorMessage = "BL number cannot exceed 50 characters")]
        public string? bl_number { get; set; }

        [MaxLength(150, ErrorMessage = "Vessel name cannot exceed 150 characters")]
        public string? vessel { get; set; }

        [MaxLength(100, ErrorMessage = "Port of loading cannot exceed 100 characters")]
        public string? port_of_loading { get; set; }

        [MaxLength(100, ErrorMessage = "Port of discharge cannot exceed 100 characters")]
        public string? port_of_discharge { get; set; }

        public DateTime? etd { get; set; }

        [Range(typeof(decimal), "0.01", "999999999999999.99", ErrorMessage = "Shipment amount must be greater than 0")]
        public decimal? shipment_amount { get; set; }
    }
}
