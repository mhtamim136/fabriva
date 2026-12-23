using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<User>> GetAllWithProfileAsync()
        {
            return await _context.Users
                .AsNoTracking()
                .Include(u => u.UserProfile)
                .OrderBy(u => u.role)
                .ThenBy(u => u.email)
                .ToListAsync();
        }

        public async Task<(List<User> Items, int TotalCount)> GetPagedWithProfileAsync(int page, int pageSize, string? search = null)
        {
            IQueryable<User> query = _context.Users
                .AsNoTracking()
                .Include(u => u.UserProfile);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(u =>
                    u.name.ToLower().Contains(term)
                    || u.email.ToLower().Contains(term)
                    || (u.UserProfile != null && u.UserProfile.address != null && u.UserProfile.address.ToLower().Contains(term)));
            }

            query = query
                .OrderByDescending(u => u.is_active)
                .ThenBy(u => u.role)
                .ThenBy(u => u.email);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        public async Task<User?> GetByIdAsync(Guid id, bool includeProfile = false, bool asNoTracking = true)
        {
            IQueryable<User> query = _context.Users;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }
            if (includeProfile)
            {
                query = query.Include(u => u.UserProfile);
            }

            return await query.FirstOrDefaultAsync(u => u.id == id);
        }

        public async Task<User?> GetByEmailAsync(string normalizedEmail, bool includeProfile = false, bool asNoTracking = false)
        {
            IQueryable<User> query = _context.Users;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }
            if (includeProfile)
            {
                query = query.Include(u => u.UserProfile);
            }

            return await query.FirstOrDefaultAsync(u => u.email == normalizedEmail);
        }

        public async Task<bool> ExistsByEmailAsync(string normalizedEmail)
        {
            return await _context.Users.AnyAsync(u => u.email == normalizedEmail);
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
        }

        public async Task<UserProfile?> GetProfileByUserIdAsync(Guid userId, bool asNoTracking = true)
        {
            IQueryable<UserProfile> query = _context.Profiles;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(p => p.user_id == userId);
        }

        public async Task<bool> RecordFailedLoginAttemptAtomicAsync(Guid userId, DateTime nowUtc, int maxAttempts, TimeSpan lockoutDuration)
        {
            var lockoutUntil = nowUtc.Add(lockoutDuration);
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
UPDATE [Users]
SET
    [lockout_end_utc] = CASE
        WHEN [failed_login_attempts] + 1 >= {maxAttempts} THEN {lockoutUntil}
        ELSE [lockout_end_utc]
    END,
    [failed_login_attempts] = CASE
        WHEN [failed_login_attempts] + 1 >= {maxAttempts} THEN 0
        ELSE [failed_login_attempts] + 1
    END
WHERE [id] = {userId}
  AND ([lockout_end_utc] IS NULL OR [lockout_end_utc] <= {nowUtc});");

            var lockoutEnd = await _context.Users
                .AsNoTracking()
                .Where(u => u.id == userId)
                .Select(u => u.lockout_end_utc)
                .FirstOrDefaultAsync();

            return lockoutEnd.HasValue && lockoutEnd.Value > nowUtc;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
