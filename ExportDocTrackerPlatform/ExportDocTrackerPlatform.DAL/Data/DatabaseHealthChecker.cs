using ExportDocTrackerPlatform.DAL.EF;

namespace ExportDocTrackerPlatform.DAL.Data
{
    public class DatabaseHealthChecker : IDatabaseHealthChecker
    {
        private readonly AppDbContext _context;

        public DatabaseHealthChecker(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.Database.CanConnectAsync(cancellationToken);
            }
            catch
            {
                return false;
            }
        }
    }
}
