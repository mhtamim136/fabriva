namespace ExportDocTrackerPlatform.BLL.DTOs
{
    public class StorageHealthDto
    {
        public string Provider { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class SystemHealthDto
    {
        public string Status { get; set; } = string.Empty;
        public string Database { get; set; } = string.Empty;
        public StorageHealthDto Storage { get; set; } = new();
        public string Ledger { get; set; } = string.Empty;
        public int FailedOutboxCount { get; set; }
        public DateTime CheckedAtUtc { get; set; }
    }
}
