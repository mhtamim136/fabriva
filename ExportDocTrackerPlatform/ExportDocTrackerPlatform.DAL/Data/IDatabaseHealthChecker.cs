namespace ExportDocTrackerPlatform.DAL.Data
{
    public interface IDatabaseHealthChecker
    {
        Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
    }
}
