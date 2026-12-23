using ExportDocTrackerPlatform.BLL.DTOs.Users;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
        {
            var result = await _userService.GetAllUsersAsync(page, pageSize, search);
            return Ok(result.Data);
        }

        [HttpGet("{id}")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _userService.GetUserByIdAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("{id}/profile")]
        [SessionAuthorizer]
        public async Task<IActionResult> GetProfile(Guid id)
        {
            var result = await _userService.GetProfileAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}/profile")]
        [SessionAuthorizer]
        public async Task<IActionResult> UpdateProfile(Guid id, [FromBody] UpdateUserProfileDto dto)
        {
            var result = await _userService.UpdateProfileAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, profile = result.Data });
        }

        [HttpPut("{id}/password")]
        [SessionAuthorizer]
        public async Task<IActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordDto dto)
        {
            var result = await _userService.ChangePasswordAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPut("{id}/status")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateUserStatusDto dto)
        {
            var result = await _userService.SetUserActiveStatusAsync(id, dto.is_active!.Value);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, user = result.Data });
        }

        [HttpPut("{id}/role")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateUserRoleDto dto)
        {
            var result = await _userService.UpdateUserRoleAsync(id, dto.role!.Value);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, user = result.Data });
        }

        [HttpPut("{id}/reset-password")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> AdminResetPassword(Guid id, [FromBody] AdminResetPasswordDto dto)
        {
            var result = await _userService.AdminResetPasswordAsync(id, dto.new_password);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }
    }
}
