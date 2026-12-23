using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IBuyerRepository
    {
        Task<List<Buyer>> GetAllOrderedAsync();
        Task<Buyer?> GetByIdAsync(Guid id, bool asNoTracking = true);
        Task<Guid?> GetBuyerIdByUserIdAsync(Guid userId);
        Task<bool> IsUserLinkedToAnotherBuyerAsync(Guid userId, Guid? excludeBuyerId = null);
        Task AddAsync(Buyer buyer);
        void SetOriginalRowVersion(Buyer buyer, byte[] rowVersion);
        Task SaveChangesAsync();
    }
}
