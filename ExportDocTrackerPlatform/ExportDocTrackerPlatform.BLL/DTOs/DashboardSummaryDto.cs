using ExportDocTrackerPlatform.BLL.DTOs.Shipments;

namespace ExportDocTrackerPlatform.BLL.DTOs
{
    public class DashboardSummaryDto
    {
        public int activeShipmentsCount { get; set; }
        public int deliveredShipmentsCount { get; set; }
        public int totalShipmentsCount { get; set; }
        public int readyToLoadCount { get; set; }
        public int readyToDispatchCount { get; set; }
        public int dispatchedToConfirmCount { get; set; }
        public int ordersCount { get; set; }
        public int ordersInProductionCount { get; set; }
        public int buyersCount { get; set; }
        public int totalDocSlots { get; set; }
        public int approvedSlots { get; set; }
        public int uploadedSlots { get; set; }
        public int pendingSlots { get; set; }
        public int readinessPct { get; set; }
        public int actionQueueTotalCount { get; set; }
        public List<ShipmentDto> actionQueue { get; set; } = new();
    }
}
