using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Orders
{
    public class ExportOrderDto
    {
        public Guid id { get; set; }
        public string order_number { get; set; } = string.Empty;
        public Guid buyer_id { get; set; }
        public string buyer_name { get; set; } = string.Empty;
        public string product_description { get; set; } = string.Empty;
        public int quantity { get; set; }
        public decimal total_amount { get; set; }
        public DateTime order_date { get; set; }
        public OrderStatus status { get; set; }
    }
}
