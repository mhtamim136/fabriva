using ExportDocTrackerPlatform.BLL.DTOs.Documents;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IDocumentService
    {
        Task<ServiceResult<DocumentDto>> UploadAsync(Guid shipmentId, UploadDocumentDto dto, string? rawDocumentType);
        Task<ServiceResult<List<DocumentDto>>> GetByShipmentAsync(Guid shipmentId);
        Task<ServiceResult<DocumentDto>> GetByIdAsync(Guid documentId);
        Task<ServiceResult<DocumentFileDto>> GetFileAsync(Guid documentId);
        Task<ServiceResult<DocumentDto>> AttestAsync(Guid documentId, AttestDocumentDto dto);
        Task<ServiceResult<VerifyDocumentResultDto>> VerifyAsync(Guid documentId, VerifyDocumentFormDto dto);
        Task<ServiceResult<DocumentDto>> RetryLedgerAsync(Guid documentId);
    }
}
