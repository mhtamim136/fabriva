using ExportDocTrackerPlatform.BLL.DTOs.Shipments;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IShipmentService
    {
        Task<ServiceResult<ShipmentDto>> CreateAsync(CreateShipmentDto dto);
        Task<ServiceResult<List<ShipmentDto>>> GetAllAsync();
        Task<ServiceResult<ShipmentDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<ShipmentDto>> UpdateAsync(Guid id, UpdateShipmentDto dto);
        Task<ServiceResult<ApproveLoadingResultDto>> ApproveLoadingAsync(Guid id);
        Task<ServiceResult<DispatchResultDto>> DispatchAsync(Guid id);
        Task<ServiceResult<ShipmentDto>> DeliverAsync(Guid id);
        Task<ServiceResult<ShipmentHistoryDto>> GetHistoryAsync(Guid id);
    }
}
