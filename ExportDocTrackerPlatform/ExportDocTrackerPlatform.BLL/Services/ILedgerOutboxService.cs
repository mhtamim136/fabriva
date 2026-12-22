using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ILedgerOutboxService
    {
        Task EnqueueRegisterDocumentAsync(Document doc);
        Task EnqueueAttestDocumentAsync(Guid documentId, Guid attestedBy, UserRole role);
        Task EnqueueShipmentStatusAsync(Guid shipmentId, ShipmentStatus status);
        Task MarkCompletedAsync(LedgerOutboxEventType eventType, Guid entityId);
        Task<int> ProcessDueAsync(CancellationToken cancellationToken = default);
    }
}
