using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IBankRepository
    {
        Task<List<Bank>> GetAllAsync();
        Task<(List<Bank> Items, int TotalCount)> GetPagedAsync(int page, int pageSize);
        Task<Bank?> GetByIdAsync(Guid id, bool asNoTracking = true);
        Task<Bank?> GetByUserIdAsync(Guid userId, bool asNoTracking = true);
        Task<bool> ExistsBySwiftBicAsync(string swiftBic, Guid? excludeBankId = null);
        Task<bool> ExistsByUserIdAsync(Guid userId, Guid? excludeBankId = null);
        Task AddAsync(Bank bank);
        void SetOriginalRowVersion(Bank bank, byte[] rowVersion);
        Task SaveChangesAsync();
    }
}
