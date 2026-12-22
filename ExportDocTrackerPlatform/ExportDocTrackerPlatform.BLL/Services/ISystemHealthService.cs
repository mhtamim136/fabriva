using ExportDocTrackerPlatform.BLL.DTOs;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ISystemHealthService
    {
        Task<ServiceResult<SystemHealthDto>> GetHealthAsync(CancellationToken cancellationToken = default);
    }
}
