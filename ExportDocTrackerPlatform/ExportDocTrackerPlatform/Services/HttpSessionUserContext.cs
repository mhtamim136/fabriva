using ExportDocTrackerPlatform.BLL.Services;

namespace ExportDocTrackerPlatform.Services
{
    public class HttpSessionUserContext : ISessionUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpSessionUserContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public bool HasHttpContext => _httpContextAccessor.HttpContext != null;

        public Guid? GetUserId()
        {
            var raw = _httpContextAccessor.HttpContext?.Session.GetString("userId");
            return Guid.TryParse(raw, out var id) ? id : null;
        }

        public string? GetEmail()
        {
            return _httpContextAccessor.HttpContext?.Session.GetString("email");
        }

        public T? GetCachedItem<T>(string key) where T : class
        {
            var items = _httpContextAccessor.HttpContext?.Items;
            if (items != null && items.TryGetValue(key, out var cached) && cached is T typed)
            {
                return typed;
            }

            return null;
        }

        public void SetCachedItem<T>(string key, T value) where T : class
        {
            var items = _httpContextAccessor.HttpContext?.Items;
            if (items != null)
            {
                items[key] = value;
            }
        }
    }
}
