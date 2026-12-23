using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Orders;
using ExportDocTrackerPlatform.DAL.Data;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class ExportOrderService : IExportOrderService
    {
        private readonly IExportOrderRepository _exportOrderRepository;
        private readonly IShipmentRepository _shipmentRepository;
        private readonly IBuyerRepository _buyerRepository;
        private readonly IBankRepository _bankRepository;
        private readonly ISwiftAdvisoryService _swiftService;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IBuyerAccessService _buyerAccessService;

        public ExportOrderService(
            IExportOrderRepository exportOrderRepository,
            IShipmentRepository shipmentRepository,
            IBuyerRepository buyerRepository,
            IBankRepository bankRepository,
            ISwiftAdvisoryService swiftService,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IBuyerAccessService buyerAccessService)
        {
            _exportOrderRepository = exportOrderRepository;
            _shipmentRepository = shipmentRepository;
            _buyerRepository = buyerRepository;
            _bankRepository = bankRepository;
            _swiftService = swiftService;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _buyerAccessService = buyerAccessService;
        }

        public async Task<ServiceResult<ExportOrderDto>> CreateAsync(CreateExportOrderDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            var normalizedOrderNumber = dto.order_number.Trim();
            var normalizedDescription = dto.product_description.Trim();

            if (normalizedOrderNumber.Length < 3)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Order number must be at least 3 non-whitespace characters.");
            }
            if (normalizedDescription.Length < 2)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Product description must be at least 2 non-whitespace characters.");
            }
            if (!dto.buyer_id.HasValue || dto.buyer_id.Value == Guid.Empty)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Valid buyer_id is required.");
            }
            if (!dto.quantity.HasValue || dto.quantity.Value <= 0)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Quantity must be greater than 0.");
            }
            if (!dto.total_amount.HasValue || dto.total_amount.Value <= 0)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Total amount must be greater than 0.");
            }

            var buyer = await _buyerRepository.GetByIdAsync(dto.buyer_id.Value, asNoTracking: true);
            if (buyer == null)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.NotFound, "Buyer not found.");
            }
            if (currentUser.role == UserRole.Exporter && buyer.exporter_user_id != currentUser.id)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only create orders for your own buyers.");
            }

            if (await _exportOrderRepository.ExistsByOrderNumberAsync(normalizedOrderNumber))
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Conflict, "An export order with this order number already exists.");
            }

            if (!dto.advising_bank_id.HasValue || dto.advising_bank_id.Value == Guid.Empty)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Valid advising_bank_id is required.");
            }

            var advisingBank = await _bankRepository.GetByIdAsync(dto.advising_bank_id.Value, asNoTracking: true);
            if (advisingBank == null)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.NotFound, "Advising bank not found.");
            }

            if (advisingBank.bank_type != BankType.AdvisingDomestic)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Assigned advising bank must have bank_type AdvisingDomestic.");
            }

            string? normalizedIssuingBic = null;
            if (!string.IsNullOrWhiteSpace(dto.issuing_swift_bic))
            {
                normalizedIssuingBic = _swiftService.NormalizeBic(dto.issuing_swift_bic);
                if (!_swiftService.IsValidBicFormat(normalizedIssuingBic))
                {
                    return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid issuing_swift_bic format (expected 8 or 11 characters).");
                }
            }

            var order = _mapper.Map<ExportOrder>(dto);
            order.id = Guid.NewGuid();
            order.exporter_user_id = currentUser.id;
            order.order_number = normalizedOrderNumber;
            order.product_description = normalizedDescription;
            order.advising_bank_id = advisingBank?.id;
            order.issuing_bank_name = string.IsNullOrWhiteSpace(dto.issuing_bank_name) ? null : dto.issuing_bank_name.Trim();
            order.issuing_swift_bic = normalizedIssuingBic;
            order.order_date = dto.order_date ?? DateTime.UtcNow;
            order.status = OrderStatus.Pending;

            await _exportOrderRepository.AddAsync(order);
            await _exportOrderRepository.SaveChangesAsync();

            order.Buyer = buyer;
            order.AdvisingBank = advisingBank;
            return ServiceResult<ExportOrderDto>.Success(_mapper.Map<ExportOrderDto>(order), ServiceStatusCodes.Created, "Export order created successfully.");
        }

        public async Task<ServiceResult<PagedResultDto<ExportOrderDto>>> GetAllAsync(int page = 1, int pageSize = 20, string? search = null, OrderStatus? status = null)
        {
            var (p, ps) = PaginationHelper.Normalize(page, pageSize);
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<PagedResultDto<ExportOrderDto>>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? buyerFilter = null;
            Guid? exporterFilter = null;
            Guid? bankFilter = null;
            if (currentUser.role == UserRole.Buyer)
            {
                var linkedBuyerId = await _buyerAccessService.GetLinkedBuyerIdAsync();
                if (!linkedBuyerId.HasValue)
                {
                    return ServiceResult<PagedResultDto<ExportOrderDto>>.Success(PaginationHelper.Create(new List<ExportOrderDto>(), p, ps, 0));
                }

                buyerFilter = linkedBuyerId.Value;
            }
            else if (currentUser.role == UserRole.Exporter)
            {
                exporterFilter = currentUser.id;
            }
            else if (currentUser.role == UserRole.Bank)
            {
                var linkedBankId = await _buyerAccessService.GetLinkedBankIdAsync();
                if (!linkedBankId.HasValue)
                {
                    return ServiceResult<PagedResultDto<ExportOrderDto>>.Success(PaginationHelper.Create(new List<ExportOrderDto>(), p, ps, 0));
                }

                bankFilter = linkedBankId.Value;
            }

            var (orders, totalCount) = await _exportOrderRepository.GetPagedOrdersWithBuyerAsync(p, ps, buyerFilter, exporterFilter, bankFilter, search, status);
            var dtos = _mapper.Map<List<ExportOrderDto>>(orders);
            return ServiceResult<PagedResultDto<ExportOrderDto>>.Success(PaginationHelper.Create(dtos, p, ps, totalCount));
        }

        public async Task<ServiceResult<ExportOrderDto>> GetByIdAsync(Guid id)
        {
            var order = await _exportOrderRepository.GetByIdWithBuyerAsync(id, asNoTracking: true);
            if (order == null)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.NotFound, "Export order not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(order))
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you do not have access to this export order.");
            }

            return ServiceResult<ExportOrderDto>.Success(_mapper.Map<ExportOrderDto>(order));
        }

        public async Task<ServiceResult<ExportOrderDto>> UpdateAsync(Guid id, UpdateExportOrderDto dto)
        {
            var order = await _exportOrderRepository.GetByIdWithBuyerAsync(id, asNoTracking: false);
            if (order == null)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.NotFound, "Export order not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserMutateOrderAsync(order))
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only update your own export orders.");
            }

            var rvCheck = RowVersionHelper.Validate(dto.row_version, order.row_version);
            if (!rvCheck.IsValid)
            {
                return ServiceResult<ExportOrderDto>.Fail(rvCheck.StatusCode, rvCheck.Message!);
            }
            _exportOrderRepository.SetOriginalRowVersion(order, rvCheck.Bytes!);

            if (order.status is OrderStatus.Shipped or OrderStatus.Delivered)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Conflict, "Cannot update an order that is already Shipped or Delivered.");
            }

            var normalizedDescription = dto.product_description.Trim();
            var contractFieldChanged =
                !string.Equals(order.product_description, normalizedDescription, StringComparison.Ordinal)
                || order.quantity != dto.quantity
                || order.total_amount != dto.total_amount;

            if (contractFieldChanged && await _shipmentRepository.HasLockedShipmentForOrderAsync(order.id))
            {
                return ServiceResult<ExportOrderDto>.Fail(
                    ServiceStatusCodes.Conflict,
                    "Cannot modify order amount, quantity, or description after a document has been attested or loading has been approved.");
            }
            if (normalizedDescription.Length < 2)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Product description must be at least 2 non-whitespace characters.");
            }
            if (!dto.quantity.HasValue || dto.quantity.Value <= 0)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Quantity must be greater than 0.");
            }
            if (!dto.total_amount.HasValue || dto.total_amount.Value <= 0)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Total amount must be greater than 0.");
            }

            var shippedTotal = await _shipmentRepository.GetTotalAmountForOrderAsync(order.id);
            if (dto.total_amount.Value < shippedTotal)
            {
                return ServiceResult<ExportOrderDto>.Fail(
                    ServiceStatusCodes.Conflict,
                    $"Cannot reduce order total_amount ({dto.total_amount.Value:0.00}) below existing shipped/allocated total ({shippedTotal:0.00}).");
            }

            if (dto.status.HasValue)
            {
                if (!Enum.IsDefined(typeof(OrderStatus), dto.status.Value))
                {
                    return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid order status.");
                }

                if (dto.status.Value is OrderStatus.Shipped or OrderStatus.Delivered)
                {
                    return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Order status cannot be set to Shipped or Delivered via PUT; use shipment dispatch/deliver endpoints.");
                }

                if (order.status == OrderStatus.InProduction && dto.status.Value == OrderStatus.Pending)
                {
                    return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.BadRequest, "Cannot revert order status from InProduction back to Pending.");
                }

                order.status = dto.status.Value;
            }

            order.product_description = normalizedDescription;
            order.quantity = dto.quantity.Value;
            order.total_amount = dto.total_amount.Value;
            if (dto.order_date.HasValue)
            {
                order.order_date = dto.order_date.Value;
            }

            await _exportOrderRepository.SaveChangesAsync();

            return ServiceResult<ExportOrderDto>.Success(_mapper.Map<ExportOrderDto>(order), ServiceStatusCodes.Ok, "Export order updated successfully.");
        }
    }
}
