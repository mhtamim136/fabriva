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
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var user = result.Data!;
            HttpContext.Session.Clear();
            HttpContext.Session.SetString("userId", user.id.ToString());
            HttpContext.Session.SetString("email", user.email);
            HttpContext.Session.SetString("role", user.role.ToString());

            return Ok(new { message = result.Message, user });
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
