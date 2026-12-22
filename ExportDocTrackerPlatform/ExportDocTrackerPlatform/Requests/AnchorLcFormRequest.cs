using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.Requests
{
    public class AnchorLcFormRequest
    {
        [Required]
        public string lc_number { get; set; } = string.Empty;

        [Required]
        public decimal? lc_amount { get; set; }

        public string lc_currency { get; set; } = "USD";

        [Required]
        public DateTime? lc_expiry_date { get; set; }

        public bool partial_shipment_allowed { get; set; } = true;

        [Required]
        public IFormFile? file { get; set; }
    }
}
