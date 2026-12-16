using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Users
{
    public class UpdateUserProfileDto
    {
        [MaxLength(150, ErrorMessage = "Display name cannot exceed 150 characters")]
        public string? name { get; set; }

        [MaxLength(100, ErrorMessage = "First name cannot exceed 100 characters")]
        public string? first_name { get; set; }

        [MaxLength(100, ErrorMessage = "Last name cannot exceed 100 characters")]
        public string? last_name { get; set; }

        [MaxLength(250, ErrorMessage = "Address cannot exceed 250 characters")]
        public string? address { get; set; }
    }
}
