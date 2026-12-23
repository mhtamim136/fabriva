using ExportDocTrackerPlatform.BLL.DTOs.Orders;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/export-orders")]
    [ApiController]
    public class ExportOrdersController : ControllerBase
    {
        private readonly IExportOrderService _exportOrderService;

        public ExportOrdersController(IExportOrderService exportOrderService)
        {
            _exportOrderService = exportOrderService;
        }

        [HttpPost]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Create([FromBody] CreateExportOrderDto dto)
        {
            var result = await _exportOrderService.CreateAsync(dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Data!.id },
                new { message = result.Message, order = result.Data });
        }

        [HttpGet]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Buyer, UserRole.Bank, UserRole.Admin)]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] OrderStatus? status = null)
        {
            var result = await _exportOrderService.GetAllAsync(page, pageSize, search, status);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Buyer, UserRole.Bank, UserRole.Admin)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _exportOrderService.GetByIdAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateExportOrderDto dto)
        {
            var result = await _exportOrderService.UpdateAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, order = result.Data });
        }
    }
}
