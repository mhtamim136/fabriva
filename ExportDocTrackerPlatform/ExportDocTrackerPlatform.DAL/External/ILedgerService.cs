using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.DAL.External
{
    public class LedgerCallResult
    {
        public bool IsSuccess { get; init; }
        public string? TxId { get; init; }
        public string? Status { get; init; }
        public string? RawResponse { get; init; }
        public string? Error { get; init; }
    }

    public class LedgerVerifyResult
    {
        public bool IsSuccess { get; init; }
        public string Result { get; init; } = "UNAVAILABLE";
        public bool Attested { get; init; }
        public string? AttestedBy { get; init; }
        public string? RawResponse { get; init; }
        public string? Error { get; init; }
    }

    public class LedgerHistoryResult
    {
        public bool IsSuccess { get; init; }
        public string? RawJson { get; init; }
        public string? Error { get; init; }
    }

    public interface ILedgerService
    {
        Task<LedgerCallResult> RegisterDocumentAsync(Guid documentId, Guid shipmentId, DocumentType documentType, string hash, Guid uploadedBy, string? dataHash = null);
        Task<LedgerCallResult> AnchorLCAsync(Guid documentId, Guid shipmentId, string fileHash, string dataHash, Guid anchoredBy);
        Task<LedgerCallResult> AttestDocumentAsync(Guid documentId, Guid attestedBy, UserRole role);
        Task<LedgerCallResult> RevokeDocumentAsync(Guid documentId, Guid revokedBy, UserRole role, string reason);
        Task<LedgerCallResult> SupersedeDocumentAsync(Guid documentId, Guid supersededByDocumentId, DocumentType? documentType = null);
        Task<LedgerVerifyResult> VerifyDocumentAsync(Guid documentId, string hash);
        Task<LedgerCallResult> UpdateShipmentStatusAsync(Guid shipmentId, ShipmentStatus status);
        Task<LedgerCallResult> ResetShipmentLoadingApprovalAsync(Guid shipmentId, string reason);
        Task<LedgerHistoryResult> GetShipmentHistoryAsync(Guid shipmentId);
        Task<LedgerHistoryResult> GetDocumentHistoryAsync(Guid documentId);
        Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default);
    }
}
