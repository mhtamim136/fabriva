using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Buyers;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IBuyerService
    {
        Task<ServiceResult<BuyerDto>> CreateAsync(CreateBuyerDto dto);
        Task<ServiceResult<PagedResultDto<BuyerDto>>> GetAllAsync(int page = 1, int pageSize = 20, string? search = null);
        Task<ServiceResult<BuyerDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<BuyerDto>> UpdateAsync(Guid id, UpdateBuyerDto dto);
    }
}
