using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class ShipmentRepository : IShipmentRepository
    {
        private readonly AppDbContext _context;

        public ShipmentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Shipment>> GetShipmentsWithOrderAndChecklistAsync(Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null)
        {
            return await BuildShipmentsQuery(buyerIdFilter, exporterUserIdFilter, advisingBankIdFilter).ToListAsync();
        }

        public async Task<DashboardShipmentStats> GetDashboardStatsAsync(UserRole role, Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null)
        {
            IQueryable<Shipment> baseQuery = _context.Shipments.AsNoTracking();
            if (buyerIdFilter.HasValue)
            {
                baseQuery = baseQuery.Where(s => s.ExportOrder != null && s.ExportOrder.buyer_id == buyerIdFilter.Value);
            }
            if (exporterUserIdFilter.HasValue)
            {
                baseQuery = baseQuery.Where(s => s.ExportOrder != null && s.ExportOrder.exporter_user_id == exporterUserIdFilter.Value);
            }
            if (advisingBankIdFilter.HasValue)
            {
                baseQuery = baseQuery.Where(s => s.ExportOrder != null && s.ExportOrder.advising_bank_id == advisingBankIdFilter.Value);
            }

            var shipmentIds = baseQuery.Select(s => s.id);
            var totalCount = await baseQuery.CountAsync();
            var deliveredCount = await baseQuery.CountAsync(s => s.status == ShipmentStatus.Delivered);
            var activeCount = totalCount - deliveredCount;
            var approvedSlots = await _context.ShipmentDocuments
                .AsNoTracking()
                .CountAsync(c => shipmentIds.Contains(c.shipment_id) && c.status == ChecklistStatus.Attested);
            var uploadedSlots = await _context.ShipmentDocuments
                .AsNoTracking()
                .CountAsync(c => shipmentIds.Contains(c.shipment_id) && c.status == ChecklistStatus.Uploaded);
            var readyToLoad = await baseQuery.CountAsync(s =>
                s.status == ShipmentStatus.Created
                && s.ShipmentDocuments.Count(c =>
                    (c.document_type == DocumentType.LC
                        || c.document_type == DocumentType.CommercialInvoice
                        || c.document_type == DocumentType.PackingList)
                    && c.status == ChecklistStatus.Attested) == 3);
            var readyToDispatch = await baseQuery.CountAsync(s =>
                (s.status == ShipmentStatus.Created || s.status == ShipmentStatus.LoadingApproved)
                && s.ShipmentDocuments.Count(c => c.status == ChecklistStatus.Attested) == 5);
            var dispatchedToConfirm = await baseQuery.CountAsync(s => s.status == ShipmentStatus.Dispatched);

            IQueryable<Shipment> queueQuery = role switch
            {
                UserRole.Bank => baseQuery.Where(s =>
                    s.status < ShipmentStatus.Dispatched
                    && s.ShipmentDocuments.Any(c =>
                        (c.document_type == DocumentType.LC
                            || c.document_type == DocumentType.CommercialInvoice
                            || c.document_type == DocumentType.PackingList)
                        && c.status == ChecklistStatus.Uploaded)),
                UserRole.Admin => baseQuery.Where(s =>
                    (s.status < ShipmentStatus.Dispatched
                        && s.ShipmentDocuments.Any(c =>
                            (c.document_type == DocumentType.BillOfLading
                                || c.document_type == DocumentType.CertificateOfOrigin)
                            && c.status == ChecklistStatus.Uploaded))
                    || (s.status == ShipmentStatus.Created
                        && s.ShipmentDocuments.Count(c =>
                            (c.document_type == DocumentType.LC
                                || c.document_type == DocumentType.CommercialInvoice
                                || c.document_type == DocumentType.PackingList)
                            && c.status == ChecklistStatus.Attested) == 3)),
                UserRole.Buyer => baseQuery.Where(s => s.status == ShipmentStatus.Dispatched),
                _ => baseQuery.Where(s => s.status == ShipmentStatus.Created || s.status == ShipmentStatus.LoadingApproved)
            };

            var queueTotal = await queueQuery.CountAsync();
            var queueTop10 = await queueQuery
                .Include(s => s.ExportOrder)
                    .ThenInclude(o => o!.Buyer)
                .Include(s => s.ExportOrder)
                    .ThenInclude(o => o!.AdvisingBank)
                .Include(s => s.ShipmentDocuments)
                .OrderBy(s => s.shipment_number)
                .Take(10)
                .ToListAsync();

            return new DashboardShipmentStats
            {
                ActiveShipmentsCount = activeCount,
                DeliveredShipmentsCount = deliveredCount,
                TotalShipmentsCount = totalCount,
                ApprovedSlots = approvedSlots,
                UploadedSlots = uploadedSlots,
                ReadyToLoadCount = readyToLoad,
                ReadyToDispatchCount = readyToDispatch,
                DispatchedToConfirmCount = dispatchedToConfirm,
                ActionQueueTotalCount = queueTotal,
                ActionQueueTop10 = queueTop10
            };
        }

        public async Task<(List<Shipment> Items, int TotalCount)> GetPagedShipmentsWithOrderAndChecklistAsync(int page, int pageSize, Guid? buyerIdFilter = null, Guid? exporterUserIdFilter = null, Guid? advisingBankIdFilter = null, string? search = null, ShipmentStatus? status = null)
        {
            var query = BuildShipmentsQuery(buyerIdFilter, exporterUserIdFilter, advisingBankIdFilter, search, status);
            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        private IQueryable<Shipment> BuildShipmentsQuery(Guid? buyerIdFilter, Guid? exporterUserIdFilter, Guid? advisingBankIdFilter, string? search = null, ShipmentStatus? status = null)
        {
            IQueryable<Shipment> query = _context.Shipments
                .AsNoTracking()
                .Include(s => s.ExportOrder)
                    .ThenInclude(o => o!.Buyer)
                .Include(s => s.ExportOrder)
                    .ThenInclude(o => o!.AdvisingBank)
                .Include(s => s.ShipmentDocuments);

            if (buyerIdFilter.HasValue)
            {
                query = query.Where(s => s.ExportOrder != null && s.ExportOrder.buyer_id == buyerIdFilter.Value);
            }
            if (exporterUserIdFilter.HasValue)
            {
                query = query.Where(s => s.ExportOrder != null && s.ExportOrder.exporter_user_id == exporterUserIdFilter.Value);
            }
            if (advisingBankIdFilter.HasValue)
            {
                query = query.Where(s => s.ExportOrder != null && s.ExportOrder.advising_bank_id == advisingBankIdFilter.Value);
            }
            if (status.HasValue)
            {
                query = query.Where(s => s.status == status.Value);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(s =>
                    s.shipment_number.ToLower().Contains(term)
                    || (s.ExportOrder != null && s.ExportOrder.order_number.ToLower().Contains(term))
                    || (s.ExportOrder != null && s.ExportOrder.product_description.ToLower().Contains(term))
                    || (s.ExportOrder != null && s.ExportOrder.Buyer != null && s.ExportOrder.Buyer.name.ToLower().Contains(term))
                    || (s.port_of_loading != null && s.port_of_loading.ToLower().Contains(term))
                    || (s.port_of_discharge != null && s.port_of_discharge.ToLower().Contains(term))
                    || (s.bl_number != null && s.bl_number.ToLower().Contains(term))
                    || (s.vessel != null && s.vessel.ToLower().Contains(term)));
            }

            return query.OrderBy(s => s.shipment_number);
        }

        public async Task<Shipment?> GetByIdWithDetailsAsync(
            Guid id,
            bool includeActiveDocs = false,
            bool includeAllDocsWithVerifications = false,
            bool asNoTracking = true)
        {
            IQueryable<Shipment> query = _context.Shipments
                .Include(s => s.ExportOrder)
                    .ThenInclude(o => o!.AdvisingBank)
                .Include(s => s.ExportOrder)
                    .ThenInclude(o => o!.Buyer)
                .Include(s => s.ShipmentDocuments);

            if (includeActiveDocs)
            {
                query = query.Include(s => s.Documents.Where(d => !d.is_replaced));
            }
            else if (includeAllDocsWithVerifications)
            {
                query = query
                    .Include(s => s.Documents)
                        .ThenInclude(d => d.UploadedByUser)
                    .Include(s => s.Documents)
                        .ThenInclude(d => d.AttestedByUser)
                    .Include(s => s.Documents)
                        .ThenInclude(d => d.DocumentVerifications)
                            .ThenInclude(v => v.VerifiedByUser);
            }

            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(s => s.id == id);
        }

        public async Task<bool> ExistsByShipmentNumberAsync(string shipmentNumber)
        {
            return await _context.Shipments.AnyAsync(s => s.shipment_number == shipmentNumber);
        }

        public async Task<bool> ExistsByBlNumberAsync(string blNumber, Guid? excludeShipmentId = null)
        {
            return await _context.Shipments.AnyAsync(s =>
                s.bl_number == blNumber && (!excludeShipmentId.HasValue || s.id != excludeShipmentId.Value));
        }

        public async Task<bool> HasUndeliveredSiblingsAsync(Guid exportOrderId, Guid excludeShipmentId)
        {
            return await _context.Shipments.AnyAsync(s =>
                s.export_order_id == exportOrderId
                && s.id != excludeShipmentId
                && s.status != ShipmentStatus.Delivered);
        }

        public async Task<bool> HasLockedShipmentForOrderAsync(Guid exportOrderId)
        {
            return await _context.Shipments.AnyAsync(s =>
                s.export_order_id == exportOrderId
                && (s.status >= ShipmentStatus.LoadingApproved
                    || s.Documents.Any(d => !d.is_replaced && d.attest_status == AttestStatus.Attested)));
        }

        public async Task<decimal> GetTotalAmountForOrderAsync(Guid exportOrderId, Guid? excludeShipmentId = null)
        {
            var rows = await _context.Shipments
                .AsNoTracking()
                .Where(s => s.export_order_id == exportOrderId
                    && (!excludeShipmentId.HasValue || s.id != excludeShipmentId.Value))
                .Select(s => new
                {
                    s.shipment_amount,
                    s.lc_amount,
                    s.lc_number,
                    s.status,
                    HasAttestedCi = s.Documents.Any(d =>
                        !d.is_replaced && d.document_type == DocumentType.CommercialInvoice && d.attest_status == AttestStatus.Attested)
                })
                .ToListAsync();

            var total = 0m;
            var countedUnallocatedLcNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var s in rows)
            {
                if (s.shipment_amount.HasValue)
                {
                    total += s.shipment_amount.Value;
                }
                else if (s.lc_amount.HasValue && (s.HasAttestedCi || s.status >= ShipmentStatus.Dispatched))
                {
                    // Avoid double-counting a shared LC ceiling across multiple shipments on the same LC number.
                    var lcKey = string.IsNullOrWhiteSpace(s.lc_number) ? null : s.lc_number.Trim();
                    if (lcKey == null || countedUnallocatedLcNumbers.Add(lcKey))
                    {
                        total += s.lc_amount.Value;
                    }
                }
            }

            return total;
        }

        public async Task AddAsync(Shipment shipment)
        {
            await _context.Shipments.AddAsync(shipment);
        }

        public void SetOriginalRowVersion(Shipment shipment, byte[] rowVersion)
        {
            _context.Entry(shipment).Property(s => s.row_version).OriginalValue = rowVersion;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
