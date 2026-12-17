using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class VerifyDocumentFormDto
    {
        [Required(ErrorMessage = "File is required for verification")]
        public FileUploadInput? file { get; set; }
    }
}
