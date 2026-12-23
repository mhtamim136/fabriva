using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Orders
{
    public class ExportOrderDto
    {
        public Guid id { get; set; }
        public string order_number { get; set; } = string.Empty;
        public Guid buyer_id { get; set; }
        public string buyer_name { get; set; } = string.Empty;
        public Guid? advising_bank_id { get; set; }
        public string? advising_bank_name { get; set; }
        public string? advising_bank_swift_bic { get; set; }
        public string? issuing_bank_name { get; set; }
        public string? issuing_swift_bic { get; set; }
        public string product_description { get; set; } = string.Empty;
        public int quantity { get; set; }
        public decimal total_amount { get; set; }
        public DateTime order_date { get; set; }
        public OrderStatus status { get; set; }
        public string row_version { get; set; } = string.Empty;
    }
}
