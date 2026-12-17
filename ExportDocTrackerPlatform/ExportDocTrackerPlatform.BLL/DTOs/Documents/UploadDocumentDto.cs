using ExportDocTrackerPlatform.DAL.Model;
using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class UploadDocumentDto
    {
        [Required(ErrorMessage = "Document type is required")]
        [EnumDataType(typeof(DocumentType), ErrorMessage = "Invalid document type")]
        public DocumentType? document_type { get; set; }

        [Required(ErrorMessage = "PDF file is required")]
        public FileUploadInput? file { get; set; }
    }
}
