using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class BuyerRepository : IBuyerRepository
    {
        private readonly AppDbContext _context;

        public BuyerRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Buyer>> GetAllOrderedAsync()
        {
            return await _context.Buyers
                .AsNoTracking()
                .OrderBy(b => b.name)
                .ToListAsync();
        }

        public async Task<(List<Buyer> Items, int TotalCount)> GetPagedOrderedAsync(int page, int pageSize, Guid? exporterUserIdFilter = null, string? search = null)
        {
            IQueryable<Buyer> query = _context.Buyers.AsNoTracking();

            if (exporterUserIdFilter.HasValue)
            {
                query = query.Where(b => b.exporter_user_id == exporterUserIdFilter.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(b =>
                    b.name.ToLower().Contains(term)
                    || b.country.ToLower().Contains(term)
                    || b.email.ToLower().Contains(term)
                    || (b.contact_person != null && b.contact_person.ToLower().Contains(term)));
            }

            query = query.OrderBy(b => b.name);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        public async Task<Buyer?> GetByIdAsync(Guid id, bool asNoTracking = true)
        {
            IQueryable<Buyer> query = _context.Buyers;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(b => b.id == id);
        }

        public async Task<Guid?> GetBuyerIdByUserIdAsync(Guid userId)
        {
            return await _context.Buyers
                .AsNoTracking()
                .Where(b => b.user_id == userId)
                .Select(b => (Guid?)b.id)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> ExistsByEmailAsync(string normalizedEmail, Guid? excludeBuyerId = null)
        {
            return await _context.Buyers.AnyAsync(b =>
                b.email == normalizedEmail && (!excludeBuyerId.HasValue || b.id != excludeBuyerId.Value));
        }

        public async Task<bool> IsUserLinkedToAnotherBuyerAsync(Guid userId, Guid? excludeBuyerId = null)
        {
            return await _context.Buyers.AnyAsync(b =>
                b.user_id == userId && (!excludeBuyerId.HasValue || b.id != excludeBuyerId.Value));
        }

        public async Task AddAsync(Buyer buyer)
        {
            await _context.Buyers.AddAsync(buyer);
        }

        public void SetOriginalRowVersion(Buyer buyer, byte[] rowVersion)
        {
            _context.Entry(buyer).Property(b => b.row_version).OriginalValue = rowVersion;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
