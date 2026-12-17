using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.Requests
{
    public class VerifyDocumentFormRequest
    {
        [Required(ErrorMessage = "File is required for verification")]
        public IFormFile? file { get; set; }
    }
}
