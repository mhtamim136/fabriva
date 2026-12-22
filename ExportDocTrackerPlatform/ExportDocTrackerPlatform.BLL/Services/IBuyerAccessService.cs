using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IBuyerAccessService
    {
        Task<Guid?> GetLinkedBuyerIdAsync();
        Task<Guid?> GetLinkedBankIdAsync();
        Task<bool> CanCurrentUserAccessBuyerAsync(Guid buyerId);
        Task<bool> CanCurrentUserAccessOrderAsync(ExportOrder order);
        Task<bool> CanCurrentUserMutateOrderAsync(ExportOrder order);
    }
}
