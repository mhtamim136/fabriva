using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Banks
{
    public class BankDto
    {
        public Guid id { get; set; }
        public Guid? user_id { get; set; }
        public string name { get; set; } = string.Empty;
        public string swift_bic { get; set; } = string.Empty;
        public string country { get; set; } = string.Empty;
        public BankType bank_type { get; set; }
        public string row_version { get; set; } = string.Empty;
    }
}
