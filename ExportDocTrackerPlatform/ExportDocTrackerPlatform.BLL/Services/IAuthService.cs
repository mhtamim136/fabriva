using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.DTOs.Users;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IAuthService
    {
        Task<ServiceResult<UserDto>> RegisterAsync(RegisterDto dto);
        Task<ServiceResult<UserDto>> LoginAsync(LoginDto dto);
    }
}
