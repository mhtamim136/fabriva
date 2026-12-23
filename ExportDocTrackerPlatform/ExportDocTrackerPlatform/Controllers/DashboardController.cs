using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/dashboard")]
    [ApiController]
    [SessionAuthorizer]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            var result = await _dashboardService.GetSummaryAsync();
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }
    }
}
