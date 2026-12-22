using ExportDocTrackerPlatform.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/health")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        private readonly ISystemHealthService _healthService;

        public HealthController(ISystemHealthService healthService)
        {
            _healthService = healthService;
        }

        [HttpGet]
        [HttpGet("/health")]
        public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
        {
            var result = await _healthService.GetHealthAsync(cancellationToken);
            return StatusCode(result.StatusCode, result.Data);
        }
    }
}
