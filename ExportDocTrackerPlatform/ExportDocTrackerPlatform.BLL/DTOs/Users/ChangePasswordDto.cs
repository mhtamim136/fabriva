using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Users
{
    public class ChangePasswordDto
    {
        [Required(ErrorMessage = "Current password is required")]
        public string current_password { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required")]
        [MinLength(8, ErrorMessage = "New password must be at least 8 characters")]
        public string new_password { get; set; } = string.Empty;
    }
}
