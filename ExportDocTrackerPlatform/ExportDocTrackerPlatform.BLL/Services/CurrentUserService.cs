using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs.Users;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private const string CachedUserKey = "__CurrentUser";
        private readonly ISessionUserContext _sessionContext;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public CurrentUserService(
            ISessionUserContext sessionContext,
            IUserRepository userRepository,
            IMapper mapper)
        {
            _sessionContext = sessionContext;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public Guid? GetCurrentUserId() => _sessionContext.GetUserId();

        public string? GetCurrentEmail() => _sessionContext.GetEmail();

        public async Task<UserDto?> GetCurrentUserAsync()
        {
            if (!_sessionContext.HasHttpContext)
            {
                return null;
            }

            var cached = _sessionContext.GetCachedItem<UserDto>(CachedUserKey);
            if (cached != null)
            {
                return cached;
            }

            var userId = GetCurrentUserId();
            var email = GetCurrentEmail();
            if (userId == null || string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var user = await _userRepository.GetByIdAsync(userId.Value, includeProfile: false, asNoTracking: true);
            if (user == null || !string.Equals(user.email, email, StringComparison.Ordinal))
            {
                return null;
            }

            var dto = _mapper.Map<UserDto>(user);
            _sessionContext.SetCachedItem(CachedUserKey, dto);
            return dto;
        }
    }
}
