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

            // Compute aggregates in SQL across ALL accessible records (no in-memory full load, no 100-item truncation).
            var stats = await _shipmentRepository.GetDashboardStatsAsync(currentUser.role, buyerFilter, exporterFilter, bankFilter);
            var ordersCount = (currentUser.role is UserRole.Exporter or UserRole.Buyer or UserRole.Admin or UserRole.Bank)
                ? (await _orderRepository.GetPagedOrdersWithBuyerAsync(1, 1, buyerFilter, exporterFilter, bankFilter)).TotalCount
                : 0;
            var ordersInProductionCount = (currentUser.role is UserRole.Exporter or UserRole.Buyer or UserRole.Admin or UserRole.Bank)
                ? (await _orderRepository.GetPagedOrdersWithBuyerAsync(1, 1, buyerFilter, exporterFilter, bankFilter, null, OrderStatus.InProduction)).TotalCount
                : 0;
            var buyersCount = (currentUser.role is UserRole.Exporter or UserRole.Admin)
                ? (await _buyerRepository.GetPagedOrderedAsync(1, 1, currentUser.role == UserRole.Exporter ? currentUser.id : null)).TotalCount
                : 0;

            var totalSlots = stats.TotalShipmentsCount * 5;
            var pendingSlots = Math.Max(0, totalSlots - stats.ApprovedSlots - stats.UploadedSlots);
            var readinessPct = totalSlots > 0 ? (int)Math.Round(stats.ApprovedSlots * 100.0 / totalSlots) : 0;

            return ServiceResult<DashboardSummaryDto>.Success(new DashboardSummaryDto
            {
                activeShipmentsCount = stats.ActiveShipmentsCount,
                deliveredShipmentsCount = stats.DeliveredShipmentsCount,
                totalShipmentsCount = stats.TotalShipmentsCount,
                readyToLoadCount = stats.ReadyToLoadCount,
                readyToDispatchCount = stats.ReadyToDispatchCount,
                dispatchedToConfirmCount = stats.DispatchedToConfirmCount,
                ordersCount = ordersCount,
                ordersInProductionCount = ordersInProductionCount,
                buyersCount = buyersCount,
                totalDocSlots = totalSlots,
                approvedSlots = stats.ApprovedSlots,
                uploadedSlots = stats.UploadedSlots,
                pendingSlots = pendingSlots,
                readinessPct = readinessPct,
                actionQueueTotalCount = stats.ActionQueueTotalCount,
                actionQueue = _mapper.Map<List<ShipmentDto>>(stats.ActionQueueTop10)
            });
        }
    }
}
