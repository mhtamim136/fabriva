using System.ComponentModel.DataAnnotations;
using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Users
{
    public class UpdateUserStatusDto
    {
        [Required]
        public bool? is_active { get; set; }
    }

    public class UpdateUserRoleDto
    {
        [Required]
        [EnumDataType(typeof(UserRole), ErrorMessage = "Invalid role. Allowed values: Exporter, Buyer, Bank, Admin")]
        public UserRole? role { get; set; }
    }

    public class AdminResetPasswordDto
    {
        [Required(ErrorMessage = "New password is required")]
        [MinLength(8, ErrorMessage = "New password must be at least 8 characters")]
        [MaxLength(100, ErrorMessage = "New password cannot exceed 100 characters")]
        [RegularExpression(@".*\S.*", ErrorMessage = "New password cannot be whitespace only")]
        public string new_password { get; set; } = string.Empty;
    }
}
