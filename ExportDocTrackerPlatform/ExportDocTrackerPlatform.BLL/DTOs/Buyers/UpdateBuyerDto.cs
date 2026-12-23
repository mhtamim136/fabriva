using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Buyers
{
    public class UpdateBuyerDto
    {
        public Guid? user_id { get; set; }

        public Guid? exporter_user_id { get; set; }

        [Required(ErrorMessage = "Buyer name is required")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Buyer name must be between 2 and 150 characters")]
        [RegularExpression(@".*\S.*", ErrorMessage = "Buyer name cannot be whitespace only")]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Country must be between 2 and 100 characters")]
        [RegularExpression(@".*\S.*", ErrorMessage = "Country cannot be whitespace only")]
        public string country { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [MaxLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
        public string email { get; set; } = string.Empty;

        [MaxLength(100, ErrorMessage = "Contact person cannot exceed 100 characters")]
        public string? contact_person { get; set; }

        [Required(ErrorMessage = "row_version is required for concurrency protection")]
        public string row_version { get; set; } = string.Empty;
    }
}
