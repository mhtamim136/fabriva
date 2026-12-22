using ExportDocTrackerPlatform.DAL.Model;
using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class AttestDocumentDto
    {
        [Required(ErrorMessage = "Decision is required")]
        [EnumDataType(typeof(AttestStatus), ErrorMessage = "Invalid decision. Allowed values: Attested, Rejected")]
        public AttestStatus? decision { get; set; }

        [MaxLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string? reason { get; set; }
    }
}
