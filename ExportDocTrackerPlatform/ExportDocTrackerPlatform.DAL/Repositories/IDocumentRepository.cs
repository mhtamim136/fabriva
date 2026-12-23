using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public interface IDocumentRepository
    {
        Task<List<Document>> GetByShipmentIdOrderedAsync(Guid shipmentId);
        Task<Document?> GetByIdWithShipmentOrderAsync(Guid documentId, bool asNoTracking = true);
        Task<Document?> GetByIdForAttestAsync(Guid documentId);
        Task<Document?> GetByIdWithAttestedByAsync(Guid documentId);
        Task<List<LedgerOutbox>> SaveUploadedDocumentWithReplacementAsync(
            Guid shipmentId,
            DocumentType docType,
            Document newDoc,
            bool isPreLoadingDoc,
            bool isAnchoredLc = false,
            Dictionary<Guid, List<string>>? siblingDiscrepancies = null);
        Task<List<Document>> GetReviewQueueAsync(UserRole role, Guid? bankId, Guid? buyerId);
        Task<(List<Document> Items, int TotalCount)> GetPagedReviewQueueAsync(UserRole role, Guid? bankId, Guid? buyerId, int page, int pageSize);
        Task AddOutboxAsync(LedgerOutbox item);
        Task AddVerificationAsync(DocumentVerification verification);
        void SetOriginalRowVersion(Document document, byte[] rowVersion);
        Task SaveChangesAsync();
    }
}
