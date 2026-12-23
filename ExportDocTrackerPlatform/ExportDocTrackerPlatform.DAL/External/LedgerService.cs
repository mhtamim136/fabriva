using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace ExportDocTrackerPlatform.DAL.External
{
    public class LedgerService : ILedgerService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<LedgerService> _logger;

        public LedgerService(HttpClient httpClient, IConfiguration configuration, ILogger<LedgerService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        private bool IsEnabled => _configuration.GetValue<bool>("Ledger:Enabled", false);

        public Task<LedgerCallResult> RegisterDocumentAsync(Guid documentId, Guid shipmentId, DocumentType documentType, string hash, Guid uploadedBy, string? dataHash = null)
        {
            var payload = new
            {
                documentId = documentId.ToString(),
                shipmentId = shipmentId.ToString(),
                documentType = documentType.ToString(),
                hash,
                dataHash = dataHash ?? string.Empty,
                uploadedBy = uploadedBy.ToString()
            };

            return PostForTxAsync("/ledger/documents", payload);
        }

        public Task<LedgerCallResult> AnchorLCAsync(Guid documentId, Guid shipmentId, string fileHash, string dataHash, Guid anchoredBy)
        {
            var payload = new
            {
                documentId = documentId.ToString(),
                shipmentId = shipmentId.ToString(),
                hash = fileHash,
                dataHash,
                anchoredBy = anchoredBy.ToString()
            };

            return PostForTxAsync("/ledger/documents/anchor-lc", payload);
        }

        public Task<LedgerCallResult> AttestDocumentAsync(Guid documentId, Guid attestedBy, UserRole role)
        {
            var payload = new
            {
                attestedBy = attestedBy.ToString(),
                role = role.ToString()
            };

            return PostForTxAsync($"/ledger/documents/{documentId}/attest", payload);
        }

        public Task<LedgerCallResult> RevokeDocumentAsync(Guid documentId, Guid revokedBy, UserRole role, string reason)
        {
            var payload = new
            {
                revokedBy = revokedBy.ToString(),
                role = role.ToString(),
                reason
            };

            return PostForTxAsync($"/ledger/documents/{documentId}/revoke", payload);
        }

        public Task<LedgerCallResult> SupersedeDocumentAsync(Guid documentId, Guid supersededByDocumentId, DocumentType? documentType = null)
        {
            var payload = new
            {
                supersededByDocumentId = supersededByDocumentId.ToString(),
                documentType = documentType?.ToString() ?? string.Empty
            };

            return PostForTxAsync($"/ledger/documents/{documentId}/supersede", payload);
        }

        public Task<LedgerCallResult> UpdateShipmentStatusAsync(Guid shipmentId, ShipmentStatus status)
        {
            var payload = new
            {
                status = status.ToString()
            };

            return PostForTxAsync($"/ledger/shipments/{shipmentId}/status", payload);
        }

        public Task<LedgerCallResult> ResetShipmentLoadingApprovalAsync(Guid shipmentId, string reason)
        {
            var payload = new
            {
                reason
            };

            return PostForTxAsync($"/ledger/shipments/{shipmentId}/reset-loading", payload);
        }

        public async Task<LedgerVerifyResult> VerifyDocumentAsync(Guid documentId, string hash)
        {
            if (!IsEnabled)
            {
                return new LedgerVerifyResult
                {
                    IsSuccess = false,
                    Error = "Ledger integration is disabled (Phase 1 fallback)."
                };
            }

            try
            {
                var response = await _httpClient.GetAsync($"/ledger/documents/{documentId}/verify?hash={Uri.EscapeDataString(hash)}");
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new LedgerVerifyResult
                    {
                        IsSuccess = false,
                        RawResponse = body,
                        Error = $"Gateway returned {(int)response.StatusCode}"
                    };
                }

                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                var result = root.TryGetProperty("result", out var resultProp) && resultProp.ValueKind == JsonValueKind.String
                    ? resultProp.GetString() ?? "MISMATCH"
                    : "MISMATCH";

                var attested = root.TryGetProperty("attested", out var attestedProp) && attestedProp.ValueKind == JsonValueKind.True;

                var attestedBy = root.TryGetProperty("attestedBy", out var attestedByProp) && attestedByProp.ValueKind == JsonValueKind.String
                    ? attestedByProp.GetString()
                    : null;

                return new LedgerVerifyResult
                {
                    IsSuccess = true,
                    Result = result,
                    Attested = attested,
                    AttestedBy = attestedBy,
                    RawResponse = body
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ledger verify fallback triggered for document {DocumentId}", documentId);
                return new LedgerVerifyResult
                {
                    IsSuccess = false,
                    Error = ex.Message
                };
            }
        }

        public Task<LedgerHistoryResult> GetShipmentHistoryAsync(Guid shipmentId) =>
            GetHistoryAsync($"/ledger/shipments/{shipmentId}/history");

        public Task<LedgerHistoryResult> GetDocumentHistoryAsync(Guid documentId) =>
            GetHistoryAsync($"/ledger/documents/{documentId}/history");

        private async Task<LedgerCallResult> PostForTxAsync(string path, object payload)
        {
            if (!IsEnabled)
            {
                return new LedgerCallResult
                {
                    IsSuccess = false,
                    Error = "Ledger integration is disabled (Phase 1 fallback)."
                };
            }

            try
            {
                var response = await _httpClient.PostAsJsonAsync(path, payload);
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new LedgerCallResult
                    {
                        IsSuccess = false,
                        RawResponse = body,
                        Error = $"Gateway returned {(int)response.StatusCode}"
                    };
                }

                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                var txId = root.TryGetProperty("txId", out var txProp) && txProp.ValueKind == JsonValueKind.String
                    ? txProp.GetString()
                    : null;

                var status = root.TryGetProperty("status", out var statusProp) && statusProp.ValueKind == JsonValueKind.String
                    ? statusProp.GetString()
                    : null;

                if (string.IsNullOrWhiteSpace(txId))
                {
                    return new LedgerCallResult
                    {
                        IsSuccess = false,
                        RawResponse = body,
                        Error = "Gateway response missing txId."
                    };
                }

                return new LedgerCallResult
                {
                    IsSuccess = true,
                    TxId = txId,
                    Status = status,
                    RawResponse = body
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ledger POST fallback triggered for path {Path}", path);
                return new LedgerCallResult
                {
                    IsSuccess = false,
                    Error = ex.Message
                };
            }
        }

        private async Task<LedgerHistoryResult> GetHistoryAsync(string path)
        {
            if (!IsEnabled)
            {
                return new LedgerHistoryResult
                {
                    IsSuccess = false,
                    Error = "Ledger integration is disabled (Phase 1 fallback)."
                };
            }

            try
            {
                var response = await _httpClient.GetAsync(path);
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new LedgerHistoryResult
                    {
                        IsSuccess = false,
                        Error = $"Gateway returned {(int)response.StatusCode}"
                    };
                }

                return new LedgerHistoryResult
                {
                    IsSuccess = true,
                    RawJson = body
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ledger history fallback triggered for path {Path}", path);
                return new LedgerHistoryResult
                {
                    IsSuccess = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            if (!IsEnabled)
            {
                return false;
            }

            try
            {
                var response = await _httpClient.GetAsync("/health", cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
