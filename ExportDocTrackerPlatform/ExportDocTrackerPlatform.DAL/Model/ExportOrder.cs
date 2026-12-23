using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("export_orders")]
    public class ExportOrder
    {
        [Key]
        public Guid id { get; set; }

        [Required(ErrorMessage = "Order number is required")]
        [MaxLength(50)]
        public string order_number { get; set; } = string.Empty;

        public Guid buyer_id { get; set; }

        public Buyer? Buyer { get; set; }

        public Guid? exporter_user_id { get; set; }

        public User? ExporterUser { get; set; }

        public Guid? advising_bank_id { get; set; }

        public Bank? AdvisingBank { get; set; }

        [MaxLength(150)]
        public string? issuing_bank_name { get; set; }

        [MaxLength(11)]
        public string? issuing_swift_bic { get; set; }

        [Required(ErrorMessage = "Product description is required")]
        [MaxLength(500)]
        public string product_description { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
        public int quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "999999999999999.99", ErrorMessage = "Total amount must be greater than 0")]
        public decimal total_amount { get; set; }

        public DateTime order_date { get; set; }

        public OrderStatus status { get; set; } = OrderStatus.Pending;

        [Timestamp]
        public byte[] row_version { get; set; } = [];

        public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
    }
}
