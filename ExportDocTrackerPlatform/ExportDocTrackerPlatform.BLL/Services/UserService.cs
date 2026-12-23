using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Users;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using Microsoft.AspNetCore.Identity;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserService(
            IUserRepository userRepository,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IPasswordHasher<User> passwordHasher)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _passwordHasher = passwordHasher;
        }

        public async Task<ServiceResult<PagedResultDto<UserDto>>> GetAllUsersAsync(int page = 1, int pageSize = 20, string? search = null)
        {
            var (p, ps) = PaginationHelper.Normalize(page, pageSize);
            var (users, totalCount) = await _userRepository.GetPagedWithProfileAsync(p, ps, search);
            var dtos = _mapper.Map<List<UserDto>>(users);
            return ServiceResult<PagedResultDto<UserDto>>.Success(PaginationHelper.Create(dtos, p, ps, totalCount));
        }

        public async Task<ServiceResult<UserDto>> GetUserByIdAsync(Guid id)
        {
            var user = await _userRepository.GetByIdAsync(id, includeProfile: true, asNoTracking: true);
            if (user == null)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            return ServiceResult<UserDto>.Success(_mapper.Map<UserDto>(user));
        }

        public async Task<ServiceResult<UserProfileDto>> GetProfileAsync(Guid targetUserId)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            if (currentUser.role != UserRole.Admin && currentUser.id != targetUserId)
            {
                return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only view your own profile.");
            }

            var profile = await _userRepository.GetProfileByUserIdAsync(targetUserId, asNoTracking: true);
            if (profile == null)
            {
                return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.NotFound, "User profile not found.");
            }

            return ServiceResult<UserProfileDto>.Success(_mapper.Map<UserProfileDto>(profile));
        }

        public async Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(Guid targetUserId, UpdateUserProfileDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            if (currentUser.id != targetUserId)
            {
                return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only update your own profile.");
            }

            var user = await _userRepository.GetByIdAsync(targetUserId, includeProfile: true, asNoTracking: false);
            if (user?.UserProfile == null)
            {
                return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.NotFound, "User profile not found.");
            }

            if (!string.IsNullOrWhiteSpace(dto.name))
            {
                var trimmedName = dto.name.Trim();
                if (trimmedName.Length < 2)
                {
                    return ServiceResult<UserProfileDto>.Fail(ServiceStatusCodes.BadRequest, "Display name must be at least 2 characters.");
                }
                user.name = trimmedName;
            }

            user.UserProfile.first_name = string.IsNullOrWhiteSpace(dto.first_name) ? null : dto.first_name.Trim();
            user.UserProfile.last_name = string.IsNullOrWhiteSpace(dto.last_name) ? null : dto.last_name.Trim();
            user.UserProfile.address = string.IsNullOrWhiteSpace(dto.address) ? null : dto.address.Trim();
            user.UserProfile.phone = string.IsNullOrWhiteSpace(dto.phone) ? null : dto.phone.Trim();

            await _userRepository.SaveChangesAsync();

            return ServiceResult<UserProfileDto>.Success(_mapper.Map<UserProfileDto>(user.UserProfile), ServiceStatusCodes.Ok, "Profile updated successfully.");
        }

        public async Task<ServiceResult<bool>> ChangePasswordAsync(Guid targetUserId, ChangePasswordDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            if (currentUser.id != targetUserId)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only change your own password.");
            }

            var user = await _userRepository.GetByIdAsync(targetUserId, includeProfile: false, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            var verify = _passwordHasher.VerifyHashedPassword(user, user.password, dto.current_password);
            if (verify == PasswordVerificationResult.Failed)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Current password is incorrect.");
            }

            if (dto.new_password == dto.current_password)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "New password must be different from the current password.");
            }

            user.password = _passwordHasher.HashPassword(user, dto.new_password);
            user.failed_login_attempts = 0;
            user.lockout_end_utc = null;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, ServiceStatusCodes.Ok, "Password updated successfully.");
        }

        public async Task<ServiceResult<UserDto>> SetUserActiveStatusAsync(Guid targetUserId, bool isActive)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (currentUser.role != UserRole.Admin)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can manage account status.");
            }
            if (currentUser.id == targetUserId && !isActive)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Conflict, "You cannot deactivate your own admin account.");
            }

            var user = await _userRepository.GetByIdAsync(targetUserId, includeProfile: true, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            user.is_active = isActive;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<UserDto>.Success(
                _mapper.Map<UserDto>(user),
                ServiceStatusCodes.Ok,
                isActive ? "User account reactivated." : "User account deactivated.");
        }

        public async Task<ServiceResult<UserDto>> UpdateUserRoleAsync(Guid targetUserId, UserRole role)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (currentUser.role != UserRole.Admin)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can change user roles.");
            }
            if (!Enum.IsDefined(typeof(UserRole), role))
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid role. Allowed values: Exporter, Buyer, Bank, Admin.");
            }
            if (currentUser.id == targetUserId && role != UserRole.Admin)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.Conflict, "You cannot remove Admin role from your own account.");
            }

            var user = await _userRepository.GetByIdAsync(targetUserId, includeProfile: true, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<UserDto>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            user.role = role;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<UserDto>.Success(
                _mapper.Map<UserDto>(user),
                ServiceStatusCodes.Ok,
                $"User role updated to {role}.");
        }

        public async Task<ServiceResult<bool>> AdminResetPasswordAsync(Guid targetUserId, string newPassword)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (currentUser.role != UserRole.Admin)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can reset user passwords.");
            }
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "New password must be at least 8 characters.");
            }

            var user = await _userRepository.GetByIdAsync(targetUserId, includeProfile: false, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            user.password = _passwordHasher.HashPassword(user, newPassword);
            user.failed_login_attempts = 0;
            user.lockout_end_utc = null;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, ServiceStatusCodes.Ok, "User password reset successfully.");
        }
    }
}
