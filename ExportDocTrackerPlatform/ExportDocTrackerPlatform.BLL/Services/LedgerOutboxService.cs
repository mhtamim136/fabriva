using ExportDocTrackerPlatform.DAL.External;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using System.Text.Json;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class LedgerOutboxService : ILedgerOutboxService
    {
        private readonly ILedgerOutboxRepository _outboxRepository;
        private readonly IDocumentRepository _documentRepository;
        private readonly ILedgerService _ledgerService;

        public LedgerOutboxService(
            ILedgerOutboxRepository outboxRepository,
            IDocumentRepository documentRepository,
            ILedgerService ledgerService)
        {
            _outboxRepository = outboxRepository;
            _documentRepository = documentRepository;
            _ledgerService = ledgerService;
        }

        public LedgerOutbox BuildEntry(LedgerOutboxEventType eventType, Guid aggregateId, Guid entityId, string payloadJson)
        {
            var now = DateTime.UtcNow;
            return new LedgerOutbox
            {
                id = Guid.NewGuid(),
                aggregate_id = aggregateId,
                event_type = eventType,
                entity_id = entityId,
                payload_json = payloadJson,
                status = LedgerOutboxStatus.Pending,
                retry_count = 0,
                max_retries = 8,
                next_retry_at = now.AddSeconds(5),
                created_at = now
            };
        }

        public async Task EnqueueRegisterDocumentAsync(Document doc)
        {
            if (await _outboxRepository.HasActiveForEntityAsync(LedgerOutboxEventType.RegisterDocument, doc.id))
            {
                return;
            }

            var payload = JsonSerializer.Serialize(new
            {
                shipmentId = doc.shipment_id,
                documentType = doc.document_type.ToString(),
                fileHash = doc.file_hash,
                dataHash = doc.data_hash,
                uploadedBy = doc.uploaded_by
            });

            await _outboxRepository.AddAsync(BuildEntry(LedgerOutboxEventType.RegisterDocument, doc.shipment_id, doc.id, payload));
            await _outboxRepository.SaveChangesAsync();
        }

        public async Task EnqueueAttestDocumentAsync(Guid shipmentId, Guid documentId, Guid attestedBy, UserRole role)
        {
            if (await _outboxRepository.HasActiveForEntityAsync(LedgerOutboxEventType.AttestDocument, documentId))
            {
                return;
            }

            var payload = JsonSerializer.Serialize(new
            {
                attestedBy,
                role = role.ToString()
            });

            await _outboxRepository.AddAsync(BuildEntry(LedgerOutboxEventType.AttestDocument, shipmentId, documentId, payload));
            await _outboxRepository.SaveChangesAsync();
        }

        public async Task EnqueueShipmentStatusAsync(Guid shipmentId, ShipmentStatus status)
        {
            var eventType = status switch
            {
                ShipmentStatus.LoadingApproved => LedgerOutboxEventType.ApproveLoadingShipment,
                ShipmentStatus.Delivered => LedgerOutboxEventType.DeliverShipment,
                _ => LedgerOutboxEventType.DispatchShipment
            };

            if (await _outboxRepository.HasActiveForEntityAsync(eventType, shipmentId))
            {
                return;
            }

            var payload = JsonSerializer.Serialize(new { status = status.ToString() });
            await _outboxRepository.AddAsync(BuildEntry(eventType, shipmentId, shipmentId, payload));
            await _outboxRepository.SaveChangesAsync();
        }

        public async Task MarkCompletedAsync(LedgerOutboxEventType eventType, Guid entityId)
        {
            await _outboxRepository.MarkCompletedForEntityAsync(eventType, entityId, DateTime.UtcNow);
            await _outboxRepository.SaveChangesAsync();
        }

        public async Task<int> ProcessDueAsync(CancellationToken cancellationToken = default)
        {
            var dueItems = await _outboxRepository.GetDuePendingAsync(DateTime.UtcNow, batchSize: 10);
            var processed = 0;

            foreach (var item in dueItems)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    var (succeeded, error) = await ProcessSingleAsync(item);
                    if (succeeded)
                    {
                        item.status = LedgerOutboxStatus.Completed;
                        item.completed_at = DateTime.UtcNow;
                        item.last_error = null;
                        processed++;
                    }
                    else
                    {
                        ApplyBackoff(item, error ?? "Ledger sync failed.");
                    }
                }
                catch (Exception ex)
                {
                    ApplyBackoff(item, ex.Message);
                }

                await _outboxRepository.SaveChangesAsync();
            }

            return processed;
        }

        private async Task<(bool Succeeded, string? Error)> ProcessSingleAsync(LedgerOutbox item)
        {
            switch (item.event_type)
            {
                case LedgerOutboxEventType.AnchorLC:
                {
                    var doc = await _documentRepository.GetByIdWithAttestedByAsync(item.entity_id);
                    if (doc == null || doc.is_replaced)
                    {
                        return (true, null);
                    }

                    if (doc.ledger_status == LedgerStatus.Registered && !string.IsNullOrWhiteSpace(doc.attest_tx_id))
                    {
                        return (true, null);
                    }

                    var res = await _ledgerService.AnchorLCAsync(
                        doc.id, doc.shipment_id, doc.file_hash, doc.data_hash ?? string.Empty, doc.attested_by ?? doc.uploaded_by);
                    if (res.IsSuccess && !string.IsNullOrWhiteSpace(res.TxId))
                    {
                        doc.ledger_tx_id = res.TxId;
                        doc.attest_tx_id = res.TxId;
                        doc.ledger_status = LedgerStatus.Registered;
                        await _documentRepository.SaveChangesAsync();
                        return (true, null);
                    }

                    return (false, res.Error);
                }

                case LedgerOutboxEventType.RegisterDocument:
                {
                    var doc = await _documentRepository.GetByIdWithAttestedByAsync(item.entity_id);
                    if (doc == null || doc.is_replaced)
                    {
                        return (true, null);
                    }

                    if (doc.ledger_status == LedgerStatus.Registered && !string.IsNullOrWhiteSpace(doc.ledger_tx_id))
                    {
                        return (true, null);
                    }

                    var res = await _ledgerService.RegisterDocumentAsync(
                        doc.id, doc.shipment_id, doc.document_type, doc.file_hash, doc.uploaded_by, doc.data_hash);

                    if (res.IsSuccess && !string.IsNullOrWhiteSpace(res.TxId))
                    {
                        doc.ledger_tx_id = res.TxId;
                        doc.ledger_status = LedgerStatus.Registered;
                        await _documentRepository.SaveChangesAsync();
                        return (true, null);
                    }

                    return (false, res.Error);
                }

                case LedgerOutboxEventType.AttestDocument:
                {
                    var doc = await _documentRepository.GetByIdWithAttestedByAsync(item.entity_id);
                    if (doc == null || doc.is_replaced || doc.attest_status != AttestStatus.Attested)
                    {
                        return (true, null);
                    }

                    if (!string.IsNullOrWhiteSpace(doc.attest_tx_id))
                    {
                        return (true, null);
                    }

                    if (doc.ledger_status != LedgerStatus.Registered)
                    {
                        var regRes = await _ledgerService.RegisterDocumentAsync(
                            doc.id, doc.shipment_id, doc.document_type, doc.file_hash, doc.uploaded_by, doc.data_hash);

                        if (!regRes.IsSuccess || string.IsNullOrWhiteSpace(regRes.TxId))
                        {
                            return (false, regRes.Error ?? "Registration prerequisite failed.");
                        }

                        doc.ledger_tx_id = regRes.TxId;
                        doc.ledger_status = LedgerStatus.Registered;
                        await _documentRepository.SaveChangesAsync();
                        await _outboxRepository.MarkCompletedForEntityAsync(
                            LedgerOutboxEventType.RegisterDocument, doc.id, DateTime.UtcNow);
                    }

                    var issuerRole = doc.AttestedByUser?.role
                        ?? (doc.document_type == DocumentType.LC ? UserRole.Bank : UserRole.Admin);
                    var issuerId = doc.attested_by ?? doc.uploaded_by;

                    var attestRes = await _ledgerService.AttestDocumentAsync(doc.id, issuerId, issuerRole);
                    if (attestRes.IsSuccess && !string.IsNullOrWhiteSpace(attestRes.TxId))
                    {
                        doc.attest_tx_id = attestRes.TxId;
                        await _documentRepository.SaveChangesAsync();
                        return (true, null);
                    }

                    var check = await _ledgerService.VerifyDocumentAsync(doc.id, doc.file_hash);
                    if (check.IsSuccess && check.Attested)
                    {
                        return (true, null);
                    }

                    return (false, attestRes.Error);
                }

                case LedgerOutboxEventType.RevokeDocument:
                {
                    var doc = await _documentRepository.GetByIdWithAttestedByAsync(item.entity_id);
                    if (doc == null)
                    {
                        return (true, null);
                    }

                    var payload = JsonDocument.Parse(item.payload_json).RootElement;
                    var reason = payload.TryGetProperty("reason", out var rProp) ? (rProp.GetString() ?? "Revoked") : "Revoked";
                    var roleStr = payload.TryGetProperty("role", out var roleProp) ? roleProp.GetString() : null;
                    var role = Enum.TryParse<UserRole>(roleStr, out var parsedRole)
                        ? parsedRole
                        : (doc.document_type == DocumentType.LC ? UserRole.Bank : UserRole.Admin);
                    var revokedBy = payload.TryGetProperty("revokedBy", out var byProp) && Guid.TryParse(byProp.GetString(), out var g)
                        ? g
                        : (doc.attested_by ?? doc.uploaded_by);

                    var res = await _ledgerService.RevokeDocumentAsync(doc.id, revokedBy, role, reason);
                    return (res.IsSuccess, res.Error);
                }

                case LedgerOutboxEventType.SupersedeDocument:
                {
                    var payload = JsonDocument.Parse(item.payload_json).RootElement;
                    var nextId = payload.TryGetProperty("supersededByDocumentId", out var p) && Guid.TryParse(p.GetString(), out var g)
                        ? g
                        : Guid.Empty;
                    DocumentType? docType = null;
                    if (payload.TryGetProperty("documentType", out var dtProp)
                        && Enum.TryParse<DocumentType>(dtProp.GetString(), out var parsedDt))
                    {
                        docType = parsedDt;
                    }
                    else
                    {
                        var doc = await _documentRepository.GetByIdWithAttestedByAsync(item.entity_id);
                        docType = doc?.document_type;
                    }
                    var res = await _ledgerService.SupersedeDocumentAsync(item.entity_id, nextId, docType);
                    return (res.IsSuccess, res.Error);
                }

                case LedgerOutboxEventType.ResetShipmentLoadingApproval:
                {
                    var payload = JsonDocument.Parse(item.payload_json).RootElement;
                    var reason = payload.TryGetProperty("reason", out var rProp) ? (rProp.GetString() ?? "Reset") : "Reset";
                    var res = await _ledgerService.ResetShipmentLoadingApprovalAsync(item.entity_id, reason);
                    return (res.IsSuccess, res.Error);
                }

                case LedgerOutboxEventType.ApproveLoadingShipment:
                {
                    var res = await _ledgerService.UpdateShipmentStatusAsync(item.entity_id, ShipmentStatus.LoadingApproved);
                    return (res.IsSuccess, res.Error);
                }

                case LedgerOutboxEventType.DispatchShipment:
                {
                    var res = await _ledgerService.UpdateShipmentStatusAsync(item.entity_id, ShipmentStatus.Dispatched);
                    return (res.IsSuccess, res.Error);
                }

                case LedgerOutboxEventType.DeliverShipment:
                {
                    var res = await _ledgerService.UpdateShipmentStatusAsync(item.entity_id, ShipmentStatus.Delivered);
                    return (res.IsSuccess, res.Error);
                }

                default:
                    return (true, null);
            }
        }

        private static void ApplyBackoff(LedgerOutbox item, string error)
        {
            item.retry_count++;
            item.last_error = error.Length > 950 ? error[..950] : error;

            if (item.retry_count >= item.max_retries)
            {
                item.status = LedgerOutboxStatus.Failed;
            }
            else
            {
                var delaySeconds = Math.Min(300, 10 * (1 << Math.Min(item.retry_count - 1, 5)));
                item.next_retry_at = DateTime.UtcNow.AddSeconds(delaySeconds);
            }
        }
    }
}
