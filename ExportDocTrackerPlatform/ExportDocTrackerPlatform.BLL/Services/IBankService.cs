using ExportDocTrackerPlatform.BLL.DTOs.Banks;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IBankService
    {
        Task<ServiceResult<BankDto>> CreateAsync(CreateBankDto dto);
        Task<ServiceResult<List<BankDto>>> GetAllAsync();
        Task<ServiceResult<BankDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<BankDto>> UpdateAsync(Guid id, UpdateBankDto dto);
    }
}
