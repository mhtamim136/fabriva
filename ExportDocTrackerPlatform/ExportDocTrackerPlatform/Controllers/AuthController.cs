using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserService _userService;

        public AuthController(
            IAuthService authService,
            ICurrentUserService currentUserService,
            IUserService userService)
        {
            _authService = authService;
            _currentUserService = currentUserService;
            _userService = userService;
        }

        [HttpPost("register")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(UsersController.GetById),
                "Users",
                new { id = result.Data!.id },
                new { message = result.Message, user = result.Data });
        }

        [HttpPost("login")]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);
            if (!result.IsSuccess)
            {
                if (result.Data?.requires_two_factor == true)
                {
                    return StatusCode(result.StatusCode, new
                    {
                        message = result.Message,
                        requires_two_factor = true
                    });
                }

                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var user = result.Data!.user!;
            HttpContext.Session.Clear();
            HttpContext.Session.SetString("userId", user.id.ToString());
            HttpContext.Session.SetString("email", user.email);
            HttpContext.Session.SetString("role", user.role.ToString());

            return Ok(new { message = result.Message, user });
        }

        [HttpPost("2fa/setup")]
        [SessionAuthorizer]
        public async Task<IActionResult> SetupTwoFactor([FromBody] TwoFactorSetupDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Unauthorized" });
            }

            var result = await _authService.SetupTwoFactorAsync(currentUser.id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new
            {
                message = result.Message,
                secret = result.Data!.secret,
                otpauth_uri = result.Data.otpauth_uri,
                already_enabled = result.Data.already_enabled
            });
        }

        [HttpPost("2fa/enable")]
        [SessionAuthorizer]
        public async Task<IActionResult> EnableTwoFactor([FromBody] TwoFactorCodeDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Unauthorized" });
            }

            var result = await _authService.EnableTwoFactorAsync(currentUser.id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new
            {
                message = result.Message,
                two_factor_enabled = result.Data!.two_factor_enabled,
                recovery_codes = result.Data.recovery_codes
            });
        }

        [HttpPost("2fa/recover")]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> RecoverTwoFactor([FromBody] TwoFactorRecoverDto dto)
        {
            var result = await _authService.RecoverTwoFactorAsync(dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var user = result.Data!.user!;
            HttpContext.Session.Clear();
            HttpContext.Session.SetString("userId", user.id.ToString());
            HttpContext.Session.SetString("email", user.email);
            HttpContext.Session.SetString("role", user.role.ToString());

            return Ok(new
            {
                message = result.Message,
                user,
                remaining_recovery_codes = result.Data.remaining_recovery_codes
            });
        }

        [HttpPost("/api/admin/users/{id}/reset-2fa")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> AdminResetTwoFactor(Guid id)
        {
            var result = await _authService.AdminResetTwoFactorAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("2fa/disable")]
        [SessionAuthorizer]
        public async Task<IActionResult> DisableTwoFactor([FromBody] TwoFactorDisableDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Unauthorized" });
            }

            var result = await _authService.DisableTwoFactorAsync(currentUser.id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, two_factor_enabled = false });
        }

        [HttpGet("me")]
        [SessionAuthorizer]
        public async Task<IActionResult> Me()
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Unauthorized" });
            }

            var result = await _userService.GetUserByIdAsync(currentUser.id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { user = result.Data });
        }

        [HttpPost("logout")]
        [SessionAuthorizer]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return Ok(new { message = "Logout successful." });
        }
    }
}
