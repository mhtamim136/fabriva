using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("buyers")]
    public class Buyer
    {
        [Key]
        public Guid id { get; set; }

        public Guid? user_id { get; set; }

        public User? User { get; set; }

        public Guid? exporter_user_id { get; set; }

        public User? ExporterUser { get; set; }

        [Required(ErrorMessage = "Buyer name is required")]
        [MaxLength(150)]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country is required")]
        [MaxLength(100)]
        public string country { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [MaxLength(100)]
        public string email { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? contact_person { get; set; }

        [Timestamp]
        public byte[] row_version { get; set; } = [];

        public ICollection<ExportOrder> ExportOrders { get; set; } = new List<ExportOrder>();
    }
}
