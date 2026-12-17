using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs.Orders;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class ExportOrderService : IExportOrderService
    {
        private readonly IExportOrderRepository _exportOrderRepository;
        private readonly IBuyerRepository _buyerRepository;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IBuyerAccessService _buyerAccessService;

        public ExportOrderService(
            IExportOrderRepository exportOrderRepository,
            IBuyerRepository buyerRepository,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IBuyerAccessService buyerAccessService)
        {
            _exportOrderRepository = exportOrderRepository;
            _buyerRepository = buyerRepository;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _buyerAccessService = buyerAccessService;
        }

        public async Task<ServiceResult<ExportOrderDto>> CreateAsync(CreateExportOrderDto dto)
        {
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

            if (await _exportOrderRepository.ExistsByOrderNumberAsync(normalizedOrderNumber))
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Conflict, "An export order with this order number already exists.");
            }

            var order = _mapper.Map<ExportOrder>(dto);
            order.id = Guid.NewGuid();
            order.order_number = normalizedOrderNumber;
            order.product_description = normalizedDescription;
            order.order_date = dto.order_date ?? DateTime.UtcNow;
            order.status = OrderStatus.Pending;

            await _exportOrderRepository.AddAsync(order);
            await _exportOrderRepository.SaveChangesAsync();

            order.Buyer = buyer;
            return ServiceResult<ExportOrderDto>.Success(_mapper.Map<ExportOrderDto>(order), ServiceStatusCodes.Created, "Export order created successfully.");
        }

        public async Task<ServiceResult<List<ExportOrderDto>>> GetAllAsync()
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<List<ExportOrderDto>>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? buyerFilter = null;
            if (currentUser.role == UserRole.Buyer)
            {
                var linkedBuyerId = await _buyerAccessService.GetLinkedBuyerIdAsync();
                if (!linkedBuyerId.HasValue)
                {
                    return ServiceResult<List<ExportOrderDto>>.Success(new List<ExportOrderDto>());
                }

                buyerFilter = linkedBuyerId.Value;
            }

            var orders = await _exportOrderRepository.GetOrdersWithBuyerAsync(buyerFilter);
            return ServiceResult<List<ExportOrderDto>>.Success(_mapper.Map<List<ExportOrderDto>>(orders));
        }

        public async Task<ServiceResult<ExportOrderDto>> GetByIdAsync(Guid id)
        {
            var order = await _exportOrderRepository.GetByIdWithBuyerAsync(id, asNoTracking: true);
            if (order == null)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.NotFound, "Export order not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessBuyerAsync(order.buyer_id))
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only view your own orders.");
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

            if (order.status is OrderStatus.Shipped or OrderStatus.Delivered)
            {
                return ServiceResult<ExportOrderDto>.Fail(ServiceStatusCodes.Conflict, "Cannot update an order that is already Shipped or Delivered.");
            }

            var normalizedDescription = dto.product_description.Trim();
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
