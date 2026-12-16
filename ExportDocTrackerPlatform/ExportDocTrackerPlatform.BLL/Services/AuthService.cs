using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.DTOs.Users;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using Microsoft.AspNetCore.Identity;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AuthService(IUserRepository userRepository, IMapper mapper, IPasswordHasher<User> passwordHasher)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _passwordHasher = passwordHasher;
        }

        public async Task<ServiceResult<UserDto>> RegisterAsync(RegisterDto dto)
        {
            var normalizedName = dto.name.Trim();
            if (normalizedName.Length < 2)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.BadRequest, "Name must be at least 2 non-whitespace characters.");
            }

            if (!dto.role.HasValue || !Enum.IsDefined(typeof(UserRole), dto.role.Value))
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid role. Allowed values: Exporter, Buyer, Bank, Admin.");
            }

            var normalizedEmail = dto.email.Trim().ToLowerInvariant();
            if (await _userRepository.ExistsByEmailAsync(normalizedEmail))
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Conflict, "A user with this email already exists.");
            }

            var user = _mapper.Map<User>(dto);
            user.id = Guid.NewGuid();
            user.name = normalizedName;
            user.email = normalizedEmail;
            user.password = _passwordHasher.HashPassword(user, dto.password);

            user.UserProfile = new UserProfile
            {
                id = Guid.NewGuid(),
                user_id = user.id
            };

            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();

            var userDto = _mapper.Map<UserDto>(user);
            return ServiceResult<UserDto>.Success(userDto, ServiceStatusCodes.Created, "User registered successfully.");
        }

        public async Task<ServiceResult<UserDto>> LoginAsync(LoginDto dto)
        {
            var normalizedEmail = dto.email.Trim().ToLowerInvariant();
            var user = await _userRepository.GetByEmailAsync(normalizedEmail, includeProfile: true, asNoTracking: false);

            if (user == null)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email or password.");
            }

            var verification = _passwordHasher.VerifyHashedPassword(user, user.password, dto.password);
            if (verification == PasswordVerificationResult.Failed)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email or password.");
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.password = _passwordHasher.HashPassword(user, dto.password);
                await _userRepository.SaveChangesAsync();
            }

            var userDto = _mapper.Map<UserDto>(user);
            return ServiceResult<UserDto>.Success(userDto, ServiceStatusCodes.Ok, "Login successful.");
        }
    }
}
