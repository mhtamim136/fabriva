using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Banks;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IBankService
    {
        Task<ServiceResult<BankDto>> CreateAsync(CreateBankDto dto);
        Task<ServiceResult<PagedResultDto<BankDto>>> GetAllAsync(int page = 1, int pageSize = 20);
        Task<ServiceResult<BankDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<BankDto>> UpdateAsync(Guid id, UpdateBankDto dto);
    }
}
