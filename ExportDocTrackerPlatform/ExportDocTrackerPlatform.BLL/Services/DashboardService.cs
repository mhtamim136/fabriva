using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Shipments;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using AutoMapper;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IDashboardService
    {
        Task<ServiceResult<DashboardSummaryDto>> GetSummaryAsync();
    }

    public class DashboardService : IDashboardService
    {
        private readonly IShipmentRepository _shipmentRepository;
        private readonly IExportOrderRepository _orderRepository;
        private readonly IBuyerRepository _buyerRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly IBuyerAccessService _buyerAccessService;
        private readonly IMapper _mapper;

        public DashboardService(
            IShipmentRepository shipmentRepository,
            IExportOrderRepository orderRepository,
            IBuyerRepository buyerRepository,
            ICurrentUserService currentUserService,
            IBuyerAccessService buyerAccessService,
            IMapper mapper)
        {
            _shipmentRepository = shipmentRepository;
            _orderRepository = orderRepository;
            _buyerRepository = buyerRepository;
            _currentUserService = currentUserService;
            _buyerAccessService = buyerAccessService;
            _mapper = mapper;
        }

        public async Task<ServiceResult<DashboardSummaryDto>> GetSummaryAsync()
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<DashboardSummaryDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? buyerFilter = null;
            Guid? exporterFilter = null;
            Guid? bankFilter = null;
            if (currentUser.role == UserRole.Buyer)
            {
                buyerFilter = await _buyerAccessService.GetLinkedBuyerIdAsync();
                if (!buyerFilter.HasValue)
                {
                    return ServiceResult<DashboardSummaryDto>.Success(new DashboardSummaryDto());
                }
            }
            else if (currentUser.role == UserRole.Exporter)
            {
                exporterFilter = currentUser.id;
            }
            else if (currentUser.role == UserRole.Bank)
            {
                bankFilter = await _buyerAccessService.GetLinkedBankIdAsync();
                if (!bankFilter.HasValue)
                {
                    return ServiceResult<DashboardSummaryDto>.Success(new DashboardSummaryDto());
                }
            }

            // Compute aggregates across ALL accessible records (no 100-item truncation).
            var allShipments = await _shipmentRepository.GetShipmentsWithOrderAndChecklistAsync(buyerFilter, exporterFilter, bankFilter);
            var ordersCount = (currentUser.role == UserRole.Exporter || currentUser.role == UserRole.Buyer || currentUser.role == UserRole.Admin)
                ? (await _orderRepository.GetPagedOrdersWithBuyerAsync(1, 1, buyerFilter, exporterFilter, bankFilter)).TotalCount
                : 0;
            var buyersCount = (currentUser.role == UserRole.Exporter || currentUser.role == UserRole.Admin)
                ? (await _buyerRepository.GetPagedOrderedAsync(1, 1, currentUser.role == UserRole.Exporter ? currentUser.id : null)).TotalCount
                : 0;

            var totalSlots = allShipments.Count * 5;
            var approvedSlots = allShipments.Sum(s => s.ShipmentDocuments.Count(c => c.status == ChecklistStatus.Attested));
            var uploadedSlots = allShipments.Sum(s => s.ShipmentDocuments.Count(c => c.status == ChecklistStatus.Uploaded));
            var pendingSlots = Math.Max(0, totalSlots - approvedSlots - uploadedSlots);
            var readinessPct = totalSlots > 0 ? (int)Math.Round(approvedSlots * 100.0 / totalSlots) : 0;

            var readyToDispatch = allShipments.Count(s =>
                (s.status == ShipmentStatus.Created || s.status == ShipmentStatus.LoadingApproved)
                && s.ShipmentDocuments.Count(c => c.status == ChecklistStatus.Attested) == 5);
            var dispatchedToConfirm = allShipments.Count(s => s.status == ShipmentStatus.Dispatched);

            var queue = allShipments.Where(s =>
            {
                return currentUser.role switch
                {
                    UserRole.Bank => s.status == ShipmentStatus.Created
                        && s.ShipmentDocuments.Any(c => (c.document_type == DocumentType.LC || c.document_type == DocumentType.CommercialInvoice || c.document_type == DocumentType.PackingList) && c.status == ChecklistStatus.Uploaded),
                    UserRole.Admin => s.status < ShipmentStatus.Dispatched
                        && s.ShipmentDocuments.Any(c => (c.document_type == DocumentType.BillOfLading || c.document_type == DocumentType.CertificateOfOrigin) && c.status == ChecklistStatus.Uploaded),
                    UserRole.Buyer => s.status == ShipmentStatus.Dispatched,
                    _ => s.status == ShipmentStatus.Created || s.status == ShipmentStatus.LoadingApproved
                };
            }).ToList();

            return ServiceResult<DashboardSummaryDto>.Success(new DashboardSummaryDto
            {
                activeShipmentsCount = allShipments.Count,
                readyToDispatchCount = readyToDispatch,
                dispatchedToConfirmCount = dispatchedToConfirm,
                ordersCount = ordersCount,
                buyersCount = buyersCount,
                totalDocSlots = totalSlots,
                approvedSlots = approvedSlots,
                uploadedSlots = uploadedSlots,
                pendingSlots = pendingSlots,
                readinessPct = readinessPct,
                actionQueueTotalCount = queue.Count,
                actionQueue = _mapper.Map<List<ShipmentDto>>(queue.Take(10).ToList())
            });
        }
    }
}
