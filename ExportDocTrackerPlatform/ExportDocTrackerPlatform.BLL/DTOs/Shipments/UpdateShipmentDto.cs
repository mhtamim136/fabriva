using ExportDocTrackerPlatform.DAL.Model;
using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class UpdateShipmentDto
    {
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

        [EnumDataType(typeof(ShipmentStatus), ErrorMessage = "Invalid shipment status")]
        public ShipmentStatus? status { get; set; }

        [Required(ErrorMessage = "row_version is required for concurrency protection")]
        public string row_version { get; set; } = string.Empty;
    }
}
