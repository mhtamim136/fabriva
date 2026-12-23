using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class ExportOrderRepository : IExportOrderRepository
    {
        private readonly AppDbContext _context;

        public ExportOrderRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<ExportOrder>> GetOrdersWithBuyerAsync(Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null)
        {
            return await BuildOrdersQuery(buyerIdFilter, exporterUserIdFilter, advisingBankIdFilter).ToListAsync();
        }

        public async Task<(List<ExportOrder> Items, int TotalCount)> GetPagedOrdersWithBuyerAsync(int page, int pageSize, Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null)
        {
            var query = BuildOrdersQuery(buyerIdFilter, exporterUserIdFilter, advisingBankIdFilter);
            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        private IQueryable<ExportOrder> BuildOrdersQuery(Guid? buyerIdFilter, Guid? exporterUserIdFilter, Guid? advisingBankIdFilter)
        {
            IQueryable<ExportOrder> query = _context.ExportOrders
                .AsNoTracking()
                .Include(o => o.Buyer)
                .Include(o => o.AdvisingBank);

            if (buyerIdFilter.HasValue)
            {
                query = query.Where(o => o.buyer_id == buyerIdFilter.Value);
            }
            if (exporterUserIdFilter.HasValue)
            {
                query = query.Where(o => o.exporter_user_id == exporterUserIdFilter.Value);
            }
            if (advisingBankIdFilter.HasValue)
            {
                query = query.Where(o => o.advising_bank_id == advisingBankIdFilter.Value);
            }

            return query
                .OrderByDescending(o => o.order_date)
                .ThenBy(o => o.order_number);
        }

        public async Task<ExportOrder?> GetByIdWithBuyerAsync(Guid id, bool asNoTracking = true)
        {
            IQueryable<ExportOrder> query = _context.ExportOrders
                .Include(o => o.Buyer)
                .Include(o => o.AdvisingBank);

            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(o => o.id == id);
        }

        public async Task<bool> ExistsByOrderNumberAsync(string orderNumber)
        {
            return await _context.ExportOrders.AnyAsync(o => o.order_number == orderNumber);
        }

        public async Task AddAsync(ExportOrder order)
        {
            await _context.ExportOrders.AddAsync(order);
        }

        public void SetOriginalRowVersion(ExportOrder order, byte[] rowVersion)
        {
            _context.Entry(order).Property(o => o.row_version).OriginalValue = rowVersion;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
