using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class WaiveDiscrepancyDto
    {
        [Required(ErrorMessage = "Waiver note is required")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "Waiver note must be between 5 and 500 characters")]
        public string note { get; set; } = string.Empty;

        [Required(ErrorMessage = "row_version is required for concurrency protection")]
        public string row_version { get; set; } = string.Empty;
    }
}
