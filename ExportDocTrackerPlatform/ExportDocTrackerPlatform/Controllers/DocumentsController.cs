using ExportDocTrackerPlatform.BLL.DTOs.Documents;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.Guard;
using ExportDocTrackerPlatform.Requests;
using Microsoft.AspNetCore.Mvc;

namespace ExportDocTrackerPlatform.Controllers
{
    [ApiController]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public DocumentsController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpPost("/api/shipments/{id}/lc")]
        [SessionAuthorizer(UserRole.Bank)]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(15 * 1024 * 1024)]
        public async Task<IActionResult> AnchorLc(Guid id, [FromForm] AnchorLcFormRequest request)
        {
            var dto = new AnchorLcDto
            {
                lc_number = request.lc_number,
                lc_amount = request.lc_amount,
                lc_currency = request.lc_currency,
                lc_expiry_date = request.lc_expiry_date,
                partial_shipment_allowed = request.partial_shipment_allowed,
                file = request.file == null
                    ? null
                    : new FileUploadInput
                    {
                        FileName = request.file.FileName ?? string.Empty,
                        Length = request.file.Length,
                        OpenReadStream = request.file.OpenReadStream
                    }
            };

            var result = await _documentService.AnchorLcAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Data!.id },
                new { message = result.Message, document = result.Data });
        }

        [HttpPost("/api/shipments/{id}/documents")]
        [SessionAuthorizer(UserRole.Exporter)]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(15 * 1024 * 1024)]
        public async Task<IActionResult> Upload(Guid id, [FromForm] UploadDocumentFormRequest request)
        {
            var rawDocType = Request.HasFormContentType
                ? Request.Form["document_type"].FirstOrDefault()
                : null;

            var dto = new UploadDocumentDto
            {
                document_type = request.document_type,
                file = request.file == null
                    ? null
                    : new FileUploadInput
                    {
                        FileName = request.file.FileName ?? string.Empty,
                        Length = request.file.Length,
                        OpenReadStream = request.file.OpenReadStream
                    }
            };

            var result = await _documentService.UploadAsync(id, dto, rawDocType);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Data!.id },
                new { message = result.Message, document = result.Data });
        }

        [HttpGet("/api/documents/review-queue")]
        [SessionAuthorizer(UserRole.Bank, UserRole.Admin, UserRole.Buyer)]
        public async Task<IActionResult> GetReviewQueue([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var result = await _documentService.GetReviewQueueAsync(page, pageSize);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("/api/shipments/{id}/documents")]
        [SessionAuthorizer]
        public async Task<IActionResult> GetByShipment(Guid id)
        {
            var result = await _documentService.GetByShipmentAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("/api/documents/{id}")]
        [SessionAuthorizer]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _documentService.GetByIdAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpGet("/api/documents/{id}/file")]
        [SessionAuthorizer]
        public async Task<IActionResult> GetFile(Guid id)
        {
            var result = await _documentService.GetFileAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var safeName = Path.GetFileName(result.Data!.FileName).Replace("\"", "");
            Response.Headers.ContentDisposition = $"inline; filename=\"{safeName}\"";
            return File(result.Data.Content, "application/pdf");
        }

        [HttpPost("/api/documents/{id}/attest")]
        [SessionAuthorizer(UserRole.Bank, UserRole.Admin)]
        public async Task<IActionResult> Attest(Guid id, [FromBody] AttestDocumentDto dto)
        {
            var result = await _documentService.AttestAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, document = result.Data });
        }

        [HttpPost("/api/documents/{id}/waive")]
        [SessionAuthorizer(UserRole.Buyer)]
        public async Task<IActionResult> Waive(Guid id, [FromBody] WaiveDiscrepancyDto dto)
        {
            var result = await _documentService.WaiveDiscrepancyAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, document = result.Data });
        }

        [HttpPost("/api/documents/{id}/verify")]
        [SessionAuthorizer(UserRole.Buyer, UserRole.Bank, UserRole.Exporter, UserRole.Admin)]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(15 * 1024 * 1024)]
        public async Task<IActionResult> Verify(Guid id, [FromForm] VerifyDocumentFormRequest request)
        {
            var dto = new VerifyDocumentFormDto
            {
                file = request.file == null
                    ? null
                    : new FileUploadInput
                    {
                        FileName = request.file.FileName ?? string.Empty,
                        Length = request.file.Length,
                        OpenReadStream = request.file.OpenReadStream
                    }
            };

            var result = await _documentService.VerifyAsync(id, dto);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPost("/api/documents/{id}/retry-ledger")]
        [SessionAuthorizer(UserRole.Exporter, UserRole.Admin)]
        public async Task<IActionResult> RetryLedger(Guid id)
        {
            var result = await _documentService.RetryLedgerAsync(id);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, document = result.Data });
        }
    }
}
