using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Users
{
    public class UserDto
    {
        public Guid id { get; set; }
        public string name { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public UserRole role { get; set; }
        public bool is_active { get; set; } = true;
        public bool two_factor_enabled { get; set; }
        public UserProfileDto? UserProfile { get; set; }
    }
}
