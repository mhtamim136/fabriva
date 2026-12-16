using ExportDocTrackerPlatform.BLL.DTOs.Users;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IUserService
    {
        Task<ServiceResult<List<UserDto>>> GetAllUsersAsync();
        Task<ServiceResult<UserDto>> GetUserByIdAsync(Guid id);
        Task<ServiceResult<UserProfileDto>> GetProfileAsync(Guid targetUserId);
        Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(Guid targetUserId, UpdateUserProfileDto dto);
        Task<ServiceResult<bool>> ChangePasswordAsync(Guid targetUserId, ChangePasswordDto dto);
    }
}
