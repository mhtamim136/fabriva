namespace ExportDocTrackerPlatform.BLL.DTOs.Buyers
{
    public class BuyerDto
    {
        public Guid id { get; set; }
        public Guid? user_id { get; set; }
        public Guid? exporter_user_id { get; set; }
        public string name { get; set; } = string.Empty;
        public string country { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public string? contact_person { get; set; }
        public string row_version { get; set; } = string.Empty;
    }
}
