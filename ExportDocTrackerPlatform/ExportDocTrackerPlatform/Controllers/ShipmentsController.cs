using ExportDocTrackerPlatform.BLL.DTOs.Shipments;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/shipments")]
    [ApiController]
    public class ShipmentsController : ControllerBase
    {
        private readonly IShipmentService _shipmentService;

        public ShipmentsController(IShipmentService shipmentService)
        {
            _shipmentService = shipmentService;
        }

        [HttpPost]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Create([FromBody] CreateShipmentDto dto)
        {
            var result = await _shipmentService.CreateAsync(dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Data!.id },
                new { message = result.Message, shipment = result.Data });
        }

        [HttpGet]
        [SessionAuthorizer]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] ShipmentStatus? status = null)
        {
            var result = await _shipmentService.GetAllAsync(page, pageSize, search, status);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("{id}")]
        [SessionAuthorizer]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _shipmentService.GetByIdAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateShipmentDto dto)
        {
            var result = await _shipmentService.UpdateAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, shipment = result.Data });
        }

        [HttpPut("{id}/approve-loading")]
        [SessionAuthorizer(UserRole.Admin)]
        public async Task<IActionResult> ApproveLoading(Guid id)
        {
            var result = await _shipmentService.ApproveLoadingAsync(id);
            if (!result.IsSuccess)
            {
                if (result.Data != null)
                {
                    return StatusCode(result.StatusCode, result.Data);
                }

                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}/dispatch")]
        [SessionAuthorizer(UserRole.Exporter)]
        public async Task<IActionResult> Dispatch(Guid id)
        {
            var result = await _shipmentService.DispatchAsync(id);
            if (!result.IsSuccess)
            {
                if (result.Data != null)
                {
                    return StatusCode(result.StatusCode, result.Data);
                }

                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}/deliver")]
        [SessionAuthorizer(UserRole.Buyer)]
        public async Task<IActionResult> Deliver(Guid id)
        {
            var result = await _shipmentService.DeliverAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, shipment = result.Data });
        }

        [HttpGet("{id}/history")]
        [SessionAuthorizer]
        public async Task<IActionResult> GetHistory(Guid id)
        {
            var result = await _shipmentService.GetHistoryAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }
    }
}
