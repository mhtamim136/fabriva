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

        public UserProfile? UserProfile { get; set; }
        public Buyer? Buyer { get; set; }
        public Bank? Bank { get; set; }

        public ICollection<Document> UploadedDocuments { get; set; } = new List<Document>();
        public ICollection<Document> AttestedDocuments { get; set; } = new List<Document>();
        public ICollection<DocumentVerification> DocumentVerifications { get; set; } = new List<DocumentVerification>();
    }
}
