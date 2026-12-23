using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Orders;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IExportOrderService
    {
        Task<ServiceResult<ExportOrderDto>> CreateAsync(CreateExportOrderDto dto);
        Task<ServiceResult<PagedResultDto<ExportOrderDto>>> GetAllAsync(int page = 1, int pageSize = 20);
        Task<ServiceResult<ExportOrderDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<ExportOrderDto>> UpdateAsync(Guid id, UpdateExportOrderDto dto);
    }
}
