using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
        public const int MaxFailedLoginAttempts = 5;
        public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ISecretProtector _secretProtector;

        public AuthService(
            IUserRepository userRepository,
            IMapper mapper,
            IPasswordHasher<User> passwordHasher,
            ISecretProtector secretProtector)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _passwordHasher = passwordHasher;
            _secretProtector = secretProtector;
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
                user_id = user.id,
                address = string.IsNullOrWhiteSpace(dto.office_address) ? null : dto.office_address.Trim()
            };

            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();

            var userDto = _mapper.Map<UserDto>(user);
            return ServiceResult<UserDto>.Success(userDto, ServiceStatusCodes.Created, "User registered successfully.");
        }

        public async Task<ServiceResult<LoginResultDto>> LoginAsync(LoginDto dto)
        {
            var normalizedEmail = dto.email.Trim().ToLowerInvariant();
            var user = await _userRepository.GetByEmailAsync(normalizedEmail, includeProfile: true, asNoTracking: false);

            if (user == null)
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email or password.");
            }

            if (!user.is_active)
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Forbidden, "This account has been deactivated. Contact your administrator.");
            }

            var now = DateTime.UtcNow;
            if (user.lockout_end_utc.HasValue && user.lockout_end_utc.Value > now)
            {
                return ServiceResult<LoginResultDto>.Fail(
                    ServiceStatusCodes.Locked,
                    "Account is temporarily locked due to repeated failed login attempts. Please try again later.");
            }

            var verification = _passwordHasher.VerifyHashedPassword(user, user.password, dto.password);
            if (verification == PasswordVerificationResult.Failed)
            {
                var locked = await RecordFailedAttemptAsync(user, now);
                return locked
                    ? ServiceResult<LoginResultDto>.Fail(
                        ServiceStatusCodes.Locked,
                        "Account is temporarily locked due to repeated failed login attempts. Please try again later.")
                    : ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email or password.");
            }

            if (user.two_factor_enabled)
            {
                if (string.IsNullOrWhiteSpace(dto.totp_code))
                {
                    return new ServiceResult<LoginResultDto>
                    {
                        StatusCode = ServiceStatusCodes.Unauthorized,
                        Message = "Two-factor authentication code is required.",
                        Data = new LoginResultDto
                        {
                            requires_two_factor = true,
                            message = "Two-factor authentication code is required."
                        }
                    };
                }

                string secret;
                try
                {
                    secret = _secretProtector.Unprotect(user.totp_secret_protected ?? string.Empty);
                }
                catch
                {
                    return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Unable to verify two-factor authentication secret.");
                }

                if (!TotpHelper.VerifyCode(secret, dto.totp_code, now))
                {
                    var locked = await RecordFailedAttemptAsync(user, now);
                    return locked
                        ? ServiceResult<LoginResultDto>.Fail(
                            ServiceStatusCodes.Locked,
                            "Account is temporarily locked due to repeated failed login attempts. Please try again later.")
                        : ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid two-factor authentication code.");
                }
            }

            var dirty = false;
            if (user.failed_login_attempts != 0 || user.lockout_end_utc.HasValue)
            {
                user.failed_login_attempts = 0;
                user.lockout_end_utc = null;
                dirty = true;
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.password = _passwordHasher.HashPassword(user, dto.password);
                dirty = true;
            }

            if (dirty)
            {
                await _userRepository.SaveChangesAsync();
            }

            var userDto = _mapper.Map<UserDto>(user);
            return ServiceResult<LoginResultDto>.Success(
                new LoginResultDto
                {
                    requires_two_factor = false,
                    message = "Login successful.",
                    user = userDto
                },
                ServiceStatusCodes.Ok,
                "Login successful.");
        }

        public async Task<ServiceResult<TwoFactorSetupResponseDto>> SetupTwoFactorAsync(Guid userId, TwoFactorSetupDto dto)
        {
            var user = await _userRepository.GetByIdAsync(userId, includeProfile: false, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<TwoFactorSetupResponseDto>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            if (_passwordHasher.VerifyHashedPassword(user, user.password, dto.password) == PasswordVerificationResult.Failed)
            {
                return ServiceResult<TwoFactorSetupResponseDto>.Fail(ServiceStatusCodes.Unauthorized, "Current password is incorrect.");
            }

            if (user.two_factor_enabled)
            {
                return ServiceResult<TwoFactorSetupResponseDto>.Success(
                    new TwoFactorSetupResponseDto { already_enabled = true },
                    ServiceStatusCodes.Ok,
                    "Two-factor authentication is already enabled.");
            }

            var secret = TotpHelper.GenerateBase32Secret();
            user.totp_pending_secret_protected = _secretProtector.Protect(secret);
            await _userRepository.SaveChangesAsync();

            var uri = TotpHelper.BuildOtpAuthUri("FABRIVA", user.email, secret);
            return ServiceResult<TwoFactorSetupResponseDto>.Success(
                new TwoFactorSetupResponseDto
                {
                    secret = secret,
                    otpauth_uri = uri,
                    already_enabled = false
                },
                ServiceStatusCodes.Ok,
                "Scan or enter this secret in your authenticator app, then confirm with a 6-digit code.");
        }

        public async Task<ServiceResult<TwoFactorEnableResultDto>> EnableTwoFactorAsync(Guid userId, TwoFactorCodeDto dto)
        {
            var user = await _userRepository.GetByIdAsync(userId, includeProfile: false, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<TwoFactorEnableResultDto>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            if (_passwordHasher.VerifyHashedPassword(user, user.password, dto.password) == PasswordVerificationResult.Failed)
            {
                return ServiceResult<TwoFactorEnableResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Current password is incorrect.");
            }

            if (user.two_factor_enabled)
            {
                return ServiceResult<TwoFactorEnableResultDto>.Fail(ServiceStatusCodes.Conflict, "Two-factor authentication is already enabled.");
            }

            if (string.IsNullOrWhiteSpace(user.totp_pending_secret_protected))
            {
                return ServiceResult<TwoFactorEnableResultDto>.Fail(ServiceStatusCodes.BadRequest, "Start two-factor setup first via POST /api/auth/2fa/setup.");
            }

            string pendingSecret;
            try
            {
                pendingSecret = _secretProtector.Unprotect(user.totp_pending_secret_protected);
            }
            catch
            {
                return ServiceResult<TwoFactorEnableResultDto>.Fail(ServiceStatusCodes.BadRequest, "Pending 2FA setup expired. Please run setup again.");
            }

            if (!TotpHelper.VerifyCode(pendingSecret, dto.code, DateTime.UtcNow))
            {
                return ServiceResult<TwoFactorEnableResultDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid verification code. Please check your authenticator app clock.");
            }

            var plainCodes = GenerateRecoveryCodes(8);
            var hashedCodes = plainCodes.Select(HashRecoveryCode).ToList();

            user.totp_secret_protected = user.totp_pending_secret_protected;
            user.totp_pending_secret_protected = null;
            user.two_factor_recovery_codes_hash = JsonSerializer.Serialize(hashedCodes);
            user.two_factor_enabled = true;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<TwoFactorEnableResultDto>.Success(
                new TwoFactorEnableResultDto
                {
                    two_factor_enabled = true,
                    recovery_codes = plainCodes
                },
                ServiceStatusCodes.Ok,
                "Two-factor authentication enabled. Save these one-time recovery codes in a safe place.");
        }

        public async Task<ServiceResult<bool>> DisableTwoFactorAsync(Guid userId, TwoFactorDisableDto dto)
        {
            var user = await _userRepository.GetByIdAsync(userId, includeProfile: false, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            if (!user.two_factor_enabled)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Two-factor authentication is not enabled.");
            }

            var passwordOk = _passwordHasher.VerifyHashedPassword(user, user.password, dto.password) != PasswordVerificationResult.Failed;
            if (!passwordOk)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Unauthorized, "Current password is incorrect.");
            }

            string secret;
            try
            {
                secret = _secretProtector.Unprotect(user.totp_secret_protected ?? string.Empty);
            }
            catch
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Unable to read existing 2FA secret.");
            }

            if (!TotpHelper.VerifyCode(secret, dto.code, DateTime.UtcNow))
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Unauthorized, "Invalid verification code.");
            }

            user.two_factor_enabled = false;
            user.totp_secret_protected = null;
            user.totp_pending_secret_protected = null;
            user.two_factor_recovery_codes_hash = null;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, ServiceStatusCodes.Ok, "Two-factor authentication disabled.");
        }

        public async Task<ServiceResult<LoginResultDto>> RecoverTwoFactorAsync(TwoFactorRecoverDto dto)
        {
            var normalizedEmail = dto.email.Trim().ToLowerInvariant();
            var user = await _userRepository.GetByEmailAsync(normalizedEmail, includeProfile: true, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email, password, or recovery code.");
            }

            if (!user.is_active)
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Forbidden, "This account has been deactivated. Contact your administrator.");
            }

            var now = DateTime.UtcNow;
            if (user.lockout_end_utc.HasValue && user.lockout_end_utc.Value > now)
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Locked, "Account is temporarily locked. Please try again later.");
            }

            if (_passwordHasher.VerifyHashedPassword(user, user.password, dto.password) == PasswordVerificationResult.Failed)
            {
                var locked = await RecordFailedAttemptAsync(user, now);
                return locked
                    ? ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Locked, "Account is temporarily locked. Please try again later.")
                    : ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email, password, or recovery code.");
            }

            if (!user.two_factor_enabled || string.IsNullOrWhiteSpace(user.two_factor_recovery_codes_hash))
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.BadRequest, "No recovery codes are available for this account.");
            }

            List<string> storedHashes;
            try
            {
                storedHashes = JsonSerializer.Deserialize<List<string>>(user.two_factor_recovery_codes_hash) ?? [];
            }
            catch
            {
                return ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.BadRequest, "Stored recovery codes are unreadable. Contact an Admin to reset 2FA.");
            }

            var candidateHash = HashRecoveryCode(dto.recovery_code);
            var matchIndex = storedHashes.FindIndex(h =>
                CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(h),
                    Encoding.ASCII.GetBytes(candidateHash)));

            if (matchIndex < 0)
            {
                var locked = await RecordFailedAttemptAsync(user, now);
                return locked
                    ? ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Locked, "Account is temporarily locked. Please try again later.")
                    : ServiceResult<LoginResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Invalid email, password, or recovery code.");
            }

            // One-time login only: consume this single code and KEEP 2FA enabled.
            storedHashes.RemoveAt(matchIndex);
            user.two_factor_recovery_codes_hash = JsonSerializer.Serialize(storedHashes);
            user.failed_login_attempts = 0;
            user.lockout_end_utc = null;
            await _userRepository.SaveChangesAsync();

            var userDto = _mapper.Map<UserDto>(user);
            return ServiceResult<LoginResultDto>.Success(
                new LoginResultDto
                {
                    requires_two_factor = false,
                    remaining_recovery_codes = storedHashes.Count,
                    message = $"Signed in using a one-time recovery code. 2FA remains enabled ({storedHashes.Count} recovery code(s) left).",
                    user = userDto
                },
                ServiceStatusCodes.Ok,
                $"Signed in using a one-time recovery code. 2FA remains enabled ({storedHashes.Count} recovery code(s) left).");
        }

        public async Task<ServiceResult<bool>> AdminResetTwoFactorAsync(Guid targetUserId)
        {
            var user = await _userRepository.GetByIdAsync(targetUserId, includeProfile: false, asNoTracking: false);
            if (user == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "User not found.");
            }

            user.two_factor_enabled = false;
            user.totp_secret_protected = null;
            user.totp_pending_secret_protected = null;
            user.two_factor_recovery_codes_hash = null;
            user.failed_login_attempts = 0;
            user.lockout_end_utc = null;
            await _userRepository.SaveChangesAsync();

            return ServiceResult<bool>.Success(true, ServiceStatusCodes.Ok, "Two-factor authentication and lockout cleared by Admin.");
        }

        public static List<string> GenerateRecoveryCodes(int count = 8)
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var codes = new List<string>(count);
            for (var i = 0; i < count; i++)
            {
                var bytes = RandomNumberGenerator.GetBytes(10);
                var chars = new char[10];
                for (var j = 0; j < 10; j++)
                {
                    chars[j] = alphabet[bytes[j] % alphabet.Length];
                }
                codes.Add($"{new string(chars, 0, 5)}-{new string(chars, 5, 5)}");
            }
            return codes;
        }

        public static string HashRecoveryCode(string code)
        {
            var normalized = code.Trim().ToUpperInvariant().Replace("-", string.Empty).Replace(" ", string.Empty);
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
        }

        private Task<bool> RecordFailedAttemptAsync(User user, DateTime now) =>
            _userRepository.RecordFailedLoginAttemptAtomicAsync(user.id, now, MaxFailedLoginAttempts, LockoutDuration);
    }
}
