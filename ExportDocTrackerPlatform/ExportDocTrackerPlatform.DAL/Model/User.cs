using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("Users")]
    public class User
    {
        [Key]
        public Guid id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [MaxLength(100)]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [MaxLength(100)]
        public string email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role is required")]
        public UserRole role { get; set; }

        public bool is_active { get; set; } = true;

        public int failed_login_attempts { get; set; } = 0;

        public DateTime? lockout_end_utc { get; set; }

        public bool two_factor_enabled { get; set; } = false;

        [MaxLength(500)]
        public string? totp_secret_protected { get; set; }

        [MaxLength(500)]
        public string? totp_pending_secret_protected { get; set; }

        [MaxLength(2000)]
        public string? two_factor_recovery_codes_hash { get; set; }

        public UserProfile? UserProfile { get; set; }
        public Buyer? Buyer { get; set; }
        public Bank? Bank { get; set; }

        public ICollection<Document> UploadedDocuments { get; set; } = new List<Document>();
        public ICollection<Document> AttestedDocuments { get; set; } = new List<Document>();
        public ICollection<DocumentVerification> DocumentVerifications { get; set; } = new List<DocumentVerification>();
    }
}
