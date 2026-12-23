using ExportDocTrackerPlatform.DAL.Model;
using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Banks
{
    public class UpdateBankDto
    {
        public Guid? user_id { get; set; }

        [Required(ErrorMessage = "Bank name is required")]
        [StringLength(150, MinimumLength = 2)]
        [RegularExpression(@".*\S.*", ErrorMessage = "Bank name cannot be whitespace only")]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "SWIFT BIC is required")]
        [StringLength(11, MinimumLength = 8)]
        public string swift_bic { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country is required")]
        [StringLength(100, MinimumLength = 2)]
        public string country { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bank type is required")]
        [EnumDataType(typeof(BankType))]
        public BankType? bank_type { get; set; }

        [Required(ErrorMessage = "row_version is required for concurrency protection")]
        public string row_version { get; set; } = string.Empty;
    }
}
