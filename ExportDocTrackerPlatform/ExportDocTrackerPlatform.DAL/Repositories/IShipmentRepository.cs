using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IShipmentRepository
    {
        Task<List<Shipment>> GetShipmentsWithOrderAndChecklistAsync(Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null);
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
