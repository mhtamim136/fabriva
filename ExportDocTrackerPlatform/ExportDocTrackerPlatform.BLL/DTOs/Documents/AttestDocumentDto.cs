using ExportDocTrackerPlatform.DAL.Model;
using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class AttestDocumentDto
    {
        [Required(ErrorMessage = "Decision is required")]
        [EnumDataType(typeof(AttestStatus), ErrorMessage = "Invalid decision. Allowed values: Attested, Rejected")]
        public AttestStatus? decision { get; set; }
    }
}
