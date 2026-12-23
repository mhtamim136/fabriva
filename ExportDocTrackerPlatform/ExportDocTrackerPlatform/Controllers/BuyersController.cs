using ExportDocTrackerPlatform.BLL.DTOs.Buyers;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/buyers")]
    [ApiController]
    public class BuyersController : ControllerBase
    {
        private readonly IBuyerService _buyerService;

        public BuyersController(IBuyerService buyerService)
        {
            _buyerService = buyerService;
        }

        [HttpPost]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Create([FromBody] CreateBuyerDto dto)
        {
            var result = await _buyerService.CreateAsync(dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Data!.id },
                new { message = result.Message, buyer = result.Data });
        }

        [HttpGet]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
        {
            var result = await _buyerService.GetAllAsync(page, pageSize, search);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _buyerService.GetByIdAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBuyerDto dto)
        {
            var result = await _buyerService.UpdateAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, buyer = result.Data });
        }
    }
}
