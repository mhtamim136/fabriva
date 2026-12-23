using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IUserRepository
    {
        Task<List<User>> GetAllWithProfileAsync();
        Task<(List<User> Items, int TotalCount)> GetPagedWithProfileAsync(int page, int pageSize, string? search = null);
        Task<User?> GetByIdAsync(Guid id, bool includeProfile = false, bool asNoTracking = true);
        Task<User?> GetByEmailAsync(string normalizedEmail, bool includeProfile = false, bool asNoTracking = false);
        Task<bool> ExistsByEmailAsync(string normalizedEmail);
        Task AddAsync(User user);
        Task<UserProfile?> GetProfileByUserIdAsync(Guid userId, bool asNoTracking = true);
        Task<bool> RecordFailedLoginAttemptAtomicAsync(Guid userId, DateTime nowUtc, int maxAttempts, TimeSpan lockoutDuration);
        Task SaveChangesAsync();
    }
}
