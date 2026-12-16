namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ISessionUserContext
    {
        bool HasHttpContext { get; }
        Guid? GetUserId();
        string? GetEmail();
        T? GetCachedItem<T>(string key) where T : class;
        void SetCachedItem<T>(string key, T value) where T : class;
    }
}
