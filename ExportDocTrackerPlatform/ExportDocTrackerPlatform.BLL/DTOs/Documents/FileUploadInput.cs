namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class FileUploadInput
    {
        public string FileName { get; set; } = string.Empty;
        public long Length { get; set; }
        public Func<Stream> OpenReadStream { get; set; } = () => Stream.Null;
    }
}
