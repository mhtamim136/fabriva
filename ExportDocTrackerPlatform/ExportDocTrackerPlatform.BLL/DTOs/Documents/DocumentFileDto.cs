namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class DocumentFileDto
    {
        public Stream Content { get; set; } = Stream.Null;
        public string FileName { get; set; } = string.Empty;
    }
}
