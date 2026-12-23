using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ILedgerOutboxService
    {
        LedgerOutbox BuildEntry(LedgerOutboxEventType eventType, Guid aggregateId, Guid entityId, string payloadJson);
        Task EnqueueRegisterDocumentAsync(Document doc);
        Task EnqueueAttestDocumentAsync(Guid shipmentId, Guid documentId, Guid attestedBy, UserRole role);
        Task EnqueueShipmentStatusAsync(Guid shipmentId, ShipmentStatus status);
        Task MarkCompletedAsync(LedgerOutboxEventType eventType, Guid entityId);
        Task<int> ProcessDueAsync(CancellationToken cancellationToken = default);
        Task<ServiceResult<PagedResultDto<LedgerOutboxItemDto>>> GetFailedAsync(int page = 1, int pageSize = 20);
        Task<ServiceResult<LedgerOutboxItemDto>> RetryFailedAsync(Guid id);
        Task<ServiceResult<int>> RetryAllFailedAsync();
    }
}
