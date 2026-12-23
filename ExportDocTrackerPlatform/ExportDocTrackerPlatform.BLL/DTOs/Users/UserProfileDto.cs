namespace ExportDocTrackerPlatform.BLL.DTOs.Users
{
    public class UserProfileDto
    {
        public Guid id { get; set; }
        public string? first_name { get; set; }
        public string? last_name { get; set; }
        public string? address { get; set; }
        public string? phone { get; set; }
        public Guid user_id { get; set; }
    }
}
