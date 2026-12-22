using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Orders
{
    public class CreateExportOrderDto
    {
        [Required(ErrorMessage = "Order number is required")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Order number must be between 3 and 50 characters")]
        [RegularExpression(@".*\S.*", ErrorMessage = "Order number cannot be whitespace only")]
        public string order_number { get; set; } = string.Empty;

        [Required(ErrorMessage = "Buyer ID is required")]
        public Guid? buyer_id { get; set; }

        public Guid? advising_bank_id { get; set; }

        [MaxLength(150, ErrorMessage = "Issuing bank name cannot exceed 150 characters")]
        public string? issuing_bank_name { get; set; }

        [MaxLength(11, ErrorMessage = "Issuing SWIFT BIC cannot exceed 11 characters")]
        public string? issuing_swift_bic { get; set; }

        [Required(ErrorMessage = "Product description is required")]
        [StringLength(500, MinimumLength = 2, ErrorMessage = "Product description must be between 2 and 500 characters")]
        [RegularExpression(@".*\S.*", ErrorMessage = "Product description cannot be whitespace only")]
        public string product_description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
        public int? quantity { get; set; }

        [Required(ErrorMessage = "Total amount is required")]
        [Range(typeof(decimal), "0.01", "999999999999999.99", ErrorMessage = "Total amount must be greater than 0")]
        public decimal? total_amount { get; set; }

        public DateTime? order_date { get; set; }
    }
}
