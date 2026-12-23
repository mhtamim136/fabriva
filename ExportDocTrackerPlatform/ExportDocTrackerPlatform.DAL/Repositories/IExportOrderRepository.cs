using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IExportOrderRepository
    {
        Task<List<ExportOrder>> GetOrdersWithBuyerAsync(Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null);
        Task<(List<ExportOrder> Items, int TotalCount)> GetPagedOrdersWithBuyerAsync(int page, int pageSize, Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null, string? search = null, OrderStatus? status = null);
        Task<ExportOrder?> GetByIdWithBuyerAsync(Guid id, bool asNoTracking = true);
        Task<bool> ExistsByOrderNumberAsync(string orderNumber);
        Task AddAsync(ExportOrder order);
        void SetOriginalRowVersion(ExportOrder order, byte[] rowVersion);
        Task SaveChangesAsync();
    }
}
