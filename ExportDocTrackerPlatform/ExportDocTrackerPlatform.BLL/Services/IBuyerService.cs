using ExportDocTrackerPlatform.BLL.DTOs.Buyers;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IBuyerService
    {
        Task<ServiceResult<BuyerDto>> CreateAsync(CreateBuyerDto dto);
        Task<ServiceResult<List<BuyerDto>>> GetAllAsync();
        Task<ServiceResult<BuyerDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<BuyerDto>> UpdateAsync(Guid id, UpdateBuyerDto dto);
    }
}
