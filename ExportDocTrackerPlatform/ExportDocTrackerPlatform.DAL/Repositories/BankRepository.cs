using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class BankRepository : IBankRepository
    {
        private readonly AppDbContext _context;

        public BankRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Bank>> GetAllAsync()
        {
            return await _context.Banks
                .AsNoTracking()
                .OrderBy(b => b.bank_type)
                .ThenBy(b => b.name)
                .ToListAsync();
        }

        public async Task<(List<Bank> Items, int TotalCount)> GetPagedAsync(int page, int pageSize)
        {
            var query = _context.Banks
                .AsNoTracking()
                .OrderBy(b => b.bank_type)
                .ThenBy(b => b.name);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        public async Task<Bank?> GetByIdAsync(Guid id, bool asNoTracking = true)
        {
            IQueryable<Bank> query = _context.Banks;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(b => b.id == id);
        }

        public async Task<Bank?> GetByUserIdAsync(Guid userId, bool asNoTracking = true)
        {
            IQueryable<Bank> query = _context.Banks;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(b => b.user_id == userId);
        }

        public async Task<bool> ExistsBySwiftBicAsync(string swiftBic, Guid? excludeBankId = null)
        {
            return await _context.Banks.AnyAsync(b =>
                b.swift_bic == swiftBic && (!excludeBankId.HasValue || b.id != excludeBankId.Value));
        }

        public async Task<bool> ExistsByUserIdAsync(Guid userId, Guid? excludeBankId = null)
        {
            return await _context.Banks.AnyAsync(b =>
                b.user_id == userId && (!excludeBankId.HasValue || b.id != excludeBankId.Value));
        }

        public async Task AddAsync(Bank bank)
        {
            await _context.Banks.AddAsync(bank);
        }

        public void SetOriginalRowVersion(Bank bank, byte[] rowVersion)
        {
            _context.Entry(bank).Property(b => b.row_version).OriginalValue = rowVersion;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
