using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("profiles")]
    public class UserProfile
    {
        [Key]
        public Guid id { get; set; }

        [MaxLength(100)]
        public string? first_name { get; set; }

        [MaxLength(100)]
        public string? last_name { get; set; }

        [MaxLength(250)]
        public string? address { get; set; }

        [MaxLength(30)]
        public string? phone { get; set; }

        public Guid user_id { get; set; }

        public User? User { get; set; }
    }
}
