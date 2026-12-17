using ExportDocTrackerPlatform.BLL.DTOs.Orders;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IExportOrderService
    {
        Task<ServiceResult<ExportOrderDto>> CreateAsync(CreateExportOrderDto dto);
        Task<ServiceResult<List<ExportOrderDto>>> GetAllAsync();
        Task<ServiceResult<ExportOrderDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<ExportOrderDto>> UpdateAsync(Guid id, UpdateExportOrderDto dto);
    }
}
