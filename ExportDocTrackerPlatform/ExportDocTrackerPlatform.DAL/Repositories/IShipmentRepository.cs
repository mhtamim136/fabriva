using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class DashboardShipmentStats
    {
        public int ActiveShipmentsCount { get; set; }
        public int DeliveredShipmentsCount { get; set; }
        public int TotalShipmentsCount { get; set; }
        public int ApprovedSlots { get; set; }
        public int UploadedSlots { get; set; }
        public int ReadyToLoadCount { get; set; }
        public int ReadyToDispatchCount { get; set; }
        public int DispatchedToConfirmCount { get; set; }
        public int ActionQueueTotalCount { get; set; }
        public List<Shipment> ActionQueueTop10 { get; set; } = new();
    }

    public interface IShipmentRepository
    {
        Task<List<Shipment>> GetShipmentsWithOrderAndChecklistAsync(Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null);
        Task<DashboardShipmentStats> GetDashboardStatsAsync(UserRole role, Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null);
        Task<(List<Shipment> Items, int TotalCount)> GetPagedShipmentsWithOrderAndChecklistAsync(int page, int pageSize, Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null, string? search = null, ShipmentStatus? status = null);
        Task<Shipment?> GetByIdWithDetailsAsync(
            Guid id,
            bool includeActiveDocs = false,
            bool includeAllDocsWithVerifications = false,
            bool asNoTracking = true);
        Task<bool> ExistsByShipmentNumberAsync(string shipmentNumber);
        Task<bool> ExistsByBlNumberAsync(string blNumber, Guid? excludeShipmentId = null);
        Task<bool> HasUndeliveredSiblingsAsync(Guid exportOrderId, Guid excludeShipmentId);
        Task<bool> HasLockedShipmentForOrderAsync(Guid exportOrderId);
        Task<decimal> GetTotalAmountForOrderAsync(Guid exportOrderId, Guid? excludeShipmentId = null);
        Task AddAsync(Shipment shipment);
        void SetOriginalRowVersion(Shipment shipment, byte[] rowVersion);
        Task SaveChangesAsync();
    }
}
