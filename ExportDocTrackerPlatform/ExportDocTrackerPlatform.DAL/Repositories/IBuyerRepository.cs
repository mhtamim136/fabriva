using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IBuyerRepository
    {
        Task<List<Buyer>> GetAllOrderedAsync();
        Task<(List<Buyer> Items, int TotalCount)> GetPagedOrderedAsync(int page, int pageSize, Guid? exporterUserIdFilter = null, string? search = null);
        Task<Buyer?> GetByIdAsync(Guid id, bool asNoTracking = true);
        Task<Guid?> GetBuyerIdByUserIdAsync(Guid userId);
        Task<bool> ExistsByEmailAsync(string normalizedEmail, Guid? excludeBuyerId = null);
        Task<bool> IsUserLinkedToAnotherBuyerAsync(Guid userId, Guid? excludeBuyerId = null);
        Task AddAsync(Buyer buyer);
        void SetOriginalRowVersion(Buyer buyer, byte[] rowVersion);
        Task SaveChangesAsync();
    }
}
