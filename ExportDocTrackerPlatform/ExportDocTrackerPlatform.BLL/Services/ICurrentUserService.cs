using ExportDocTrackerPlatform.BLL.DTOs.Users;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ICurrentUserService
    {
        Guid? GetCurrentUserId();
        string? GetCurrentEmail();
        Task<UserDto?> GetCurrentUserAsync();
    }
}
