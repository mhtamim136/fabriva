using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("shipments")]
    public class Shipment
    {
        [Key]
        public Guid id { get; set; }

        [Required(ErrorMessage = "Shipment number is required")]
        [MaxLength(50)]
        public string shipment_number { get; set; } = string.Empty;

        public Guid export_order_id { get; set; }

        public ExportOrder? ExportOrder { get; set; }

        [MaxLength(50)]
        public string? bl_number { get; set; }

        [MaxLength(150)]
        public string? vessel { get; set; }

        [MaxLength(100)]
        public string? port_of_loading { get; set; }

        [MaxLength(100)]
        public string? port_of_discharge { get; set; }

        public DateTime? etd { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? shipment_amount { get; set; }

        public ShipmentStatus status { get; set; } = ShipmentStatus.Created;

        public DateTime? loading_approved_at { get; set; }

        public Guid? loading_approved_by { get; set; }

        public ICollection<Document> Documents { get; set; } = new List<Document>();
        public ICollection<ShipmentDocument> ShipmentDocuments { get; set; } = new List<ShipmentDocument>();
    }
}
