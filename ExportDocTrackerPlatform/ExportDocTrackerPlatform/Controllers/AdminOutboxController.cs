using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/admin/outbox")]
    [ApiController]
    [SessionAuthorizer(UserRole.Admin)]
    public class AdminOutboxController : ControllerBase
    {
        private readonly ILedgerOutboxService _outboxService;

        public AdminOutboxController(ILedgerOutboxService outboxService)
        {
            _outboxService = outboxService;
        }

        [HttpGet("failed")]
        public async Task<IActionResult> GetFailed([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var result = await _outboxService.GetFailedAsync(page, pageSize);
            return Ok(result.Data);
        }

        [HttpPost("{id}/retry")]
        public async Task<IActionResult> Retry(Guid id)
        {
            var result = await _outboxService.RetryFailedAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, item = result.Data });
        }

        [HttpPost("retry-all-failed")]
        public async Task<IActionResult> RetryAllFailed()
        {
            var result = await _outboxService.RetryAllFailedAsync();
            return Ok(new { message = result.Message, reset_count = result.Data });
        }
    }
}
