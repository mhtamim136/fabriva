using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IDocumentRepository
    {
        Task<List<Document>> GetByShipmentIdOrderedAsync(Guid shipmentId);
        Task<Document?> GetByIdWithShipmentOrderAsync(Guid documentId, bool asNoTracking = true);
        Task<Document?> GetByIdForAttestAsync(Guid documentId);
        Task<Document?> GetByIdWithAttestedByAsync(Guid documentId);
        Task SaveUploadedDocumentWithReplacementAsync(Guid shipmentId, DocumentType docType, Document newDoc);
        Task AddVerificationAsync(DocumentVerification verification);
        Task SaveChangesAsync();
    }
}
