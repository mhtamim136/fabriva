using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Users;
using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IUserService
    {
        Task<ServiceResult<PagedResultDto<UserDto>>> GetAllUsersAsync(int page = 1, int pageSize = 20, string? search = null);
        Task<ServiceResult<UserDto>> GetUserByIdAsync(Guid id);
        Task<ServiceResult<UserProfileDto>> GetProfileAsync(Guid targetUserId);
        Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(Guid targetUserId, UpdateUserProfileDto dto);
        Task<ServiceResult<bool>> ChangePasswordAsync(Guid targetUserId, ChangePasswordDto dto);
        Task<ServiceResult<UserDto>> SetUserActiveStatusAsync(Guid targetUserId, bool isActive);
        Task<ServiceResult<UserDto>> UpdateUserRoleAsync(Guid targetUserId, UserRole role);
        Task<ServiceResult<bool>> AdminResetPasswordAsync(Guid targetUserId, string newPassword);
    }
}
