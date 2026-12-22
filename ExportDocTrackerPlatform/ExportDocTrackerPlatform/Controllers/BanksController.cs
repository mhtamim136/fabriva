using ExportDocTrackerPlatform.BLL.DTOs.Banks;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [Route("api/banks")]
    [ApiController]
    public class BanksController : ControllerBase
    {
        private readonly IBankService _bankService;

        public BanksController(IBankService bankService)
        {
            _bankService = bankService;
        }

        [HttpPost]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Create([FromBody] CreateBankDto dto)
        {
            var result = await _bankService.CreateAsync(dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Data!.id },
                new { message = result.Message, bank = result.Data });
        }

        [HttpGet]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin, UserRole.Bank)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _bankService.GetAllAsync();
            return Ok(result.Data);
        }

        [HttpGet("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin, UserRole.Bank)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _bankService.GetByIdAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPut("{id}")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBankDto dto)
        {
            var result = await _bankService.UpdateAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, bank = result.Data });
        }
    }
}
