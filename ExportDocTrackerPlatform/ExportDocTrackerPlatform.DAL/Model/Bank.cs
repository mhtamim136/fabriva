using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("banks")]
    public class Bank
    {
        [Key]
        public Guid id { get; set; }

        public Guid? user_id { get; set; }

        public User? User { get; set; }

        [Required]
        [MaxLength(150)]
        public string name { get; set; } = string.Empty;

        [Required]
        [MaxLength(11)]
        public string swift_bic { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string country { get; set; } = string.Empty;

        public BankType bank_type { get; set; } = BankType.AdvisingDomestic;

        [Timestamp]
        public byte[] row_version { get; set; } = [];

        public ICollection<ExportOrder> AdvisedOrders { get; set; } = new List<ExportOrder>();
    }
}
