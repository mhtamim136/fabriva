using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class AnchorLcDto
    {
        [Required(ErrorMessage = "LC number is required")]
        [MaxLength(60)]
        public string lc_number { get; set; } = string.Empty;

        [Required(ErrorMessage = "LC amount is required")]
        [Range(typeof(decimal), "0.01", "999999999999999.99", ErrorMessage = "LC amount must be greater than 0")]
        public decimal? lc_amount { get; set; }

        [MaxLength(10)]
        public string lc_currency { get; set; } = "USD";

        [Required(ErrorMessage = "LC expiry date is required")]
        public DateTime? lc_expiry_date { get; set; }

        public bool partial_shipment_allowed { get; set; } = true;

        public FileUploadInput? file { get; set; }
    }
}
