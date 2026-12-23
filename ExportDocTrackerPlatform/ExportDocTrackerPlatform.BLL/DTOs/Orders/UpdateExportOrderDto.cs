using ExportDocTrackerPlatform.DAL.Model;
using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Orders
{
    public class UpdateExportOrderDto
    {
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

        [EnumDataType(typeof(OrderStatus), ErrorMessage = "Invalid order status")]
        public OrderStatus? status { get; set; }

        [Required(ErrorMessage = "row_version is required for concurrency protection")]
        public string row_version { get; set; } = string.Empty;
    }
}
