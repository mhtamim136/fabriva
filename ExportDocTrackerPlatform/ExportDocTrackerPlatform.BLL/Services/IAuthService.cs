using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.DTOs.Users;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IAuthService
    {
        Task<ServiceResult<UserDto>> RegisterAsync(RegisterDto dto);
        Task<ServiceResult<LoginResultDto>> LoginAsync(LoginDto dto);
        Task<ServiceResult<TwoFactorSetupResponseDto>> SetupTwoFactorAsync(Guid userId, TwoFactorSetupDto dto);
        Task<ServiceResult<TwoFactorEnableResultDto>> EnableTwoFactorAsync(Guid userId, TwoFactorCodeDto dto);
        Task<ServiceResult<bool>> DisableTwoFactorAsync(Guid userId, TwoFactorDisableDto dto);
        Task<ServiceResult<LoginResultDto>> RecoverTwoFactorAsync(TwoFactorRecoverDto dto);
        Task<ServiceResult<bool>> AdminResetTwoFactorAsync(Guid targetUserId);
    }
}
