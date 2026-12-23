using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ExportDocTrackerPlatform.DAL.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly AppDbContext _context;

        public DocumentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Document>> GetByShipmentIdOrderedAsync(Guid shipmentId)
        {
            return await _context.Documents
                .AsNoTracking()
                .Where(d => d.shipment_id == shipmentId)
                .OrderBy(d => d.document_type)
                .ThenByDescending(d => d.uploaded_at)
                .ToListAsync();
        }

        public async Task<Document?> GetByIdWithShipmentOrderAsync(Guid documentId, bool asNoTracking = true)
        {
            IQueryable<Document> query = _context.Documents
                .Include(d => d.Shipment)
                    .ThenInclude(s => s!.ExportOrder);

            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(d => d.id == documentId);
        }

        public async Task<Document?> GetByIdForAttestAsync(Guid documentId)
        {
            return await _context.Documents
                .Include(d => d.Shipment)
                    .ThenInclude(s => s!.ExportOrder)
                .Include(d => d.Shipment)
                    .ThenInclude(s => s!.ShipmentDocuments)
                .FirstOrDefaultAsync(d => d.id == documentId);
        }

        public async Task<Document?> GetByIdWithAttestedByAsync(Guid documentId)
        {
            return await _context.Documents
                .Include(d => d.AttestedByUser)
                .Include(d => d.Shipment)
                    .ThenInclude(s => s!.ExportOrder)
                .FirstOrDefaultAsync(d => d.id == documentId);
        }

        public async Task<List<Document>> GetReviewQueueAsync(UserRole role, Guid? bankId, Guid? buyerId)
        {
            var query = BuildReviewQueueQuery(role, bankId, buyerId);
            return query == null ? new List<Document>() : await query.ToListAsync();
        }

        public async Task<(List<Document> Items, int TotalCount)> GetPagedReviewQueueAsync(UserRole role, Guid? bankId, Guid? buyerId, int page, int pageSize)
        {
            var query = BuildReviewQueueQuery(role, bankId, buyerId);
            if (query == null)
            {
                return (new List<Document>(), 0);
            }

            var totalCount = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, totalCount);
        }

        private IQueryable<Document>? BuildReviewQueueQuery(UserRole role, Guid? bankId, Guid? buyerId)
        {
            IQueryable<Document> query = _context.Documents
                .AsNoTracking()
                .Include(d => d.Shipment)
                    .ThenInclude(s => s!.ExportOrder)
                .Where(d => !d.is_replaced
                    && d.Shipment != null
                    && d.Shipment.status < ShipmentStatus.Dispatched);

            if (role == UserRole.Bank)
            {
                if (!bankId.HasValue)
                {
                    return null;
                }
                query = query.Where(d =>
                    (d.document_type == DocumentType.CommercialInvoice || d.document_type == DocumentType.PackingList)
                    && d.attest_status != AttestStatus.Attested
                    && d.Shipment!.ExportOrder != null
                    && d.Shipment.ExportOrder.advising_bank_id == bankId.Value);
            }
            else if (role == UserRole.Admin)
            {
                query = query.Where(d =>
                    (d.document_type == DocumentType.BillOfLading || d.document_type == DocumentType.CertificateOfOrigin)
                    && d.attest_status != AttestStatus.Attested);
            }
            else if (role == UserRole.Buyer)
            {
                if (!buyerId.HasValue)
                {
                    return null;
                }
                query = query.Where(d =>
                    d.precheck_status == PrecheckStatus.Failed
                    && !d.waived_by_buyer
                    && d.Shipment!.ExportOrder != null
                    && d.Shipment.ExportOrder.buyer_id == buyerId.Value);
            }
            else
            {
                return null;
            }

            return query.OrderBy(d => d.uploaded_at);
        }

        public async Task<List<LedgerOutbox>> SaveUploadedDocumentWithReplacementAsync(
            Guid shipmentId,
            DocumentType docType,
            Document newDoc,
            bool isPreLoadingDoc,
            bool isAnchoredLc = false,
            Dictionary<Guid, List<string>>? siblingDiscrepancies = null)
        {
            var createdOutbox = new List<LedgerOutbox>();
            var now = DateTime.UtcNow;

            await using var tx = await _context.Database.BeginTransactionAsync();

            var existingActive = await _context.Documents
                .FirstOrDefaultAsync(d => d.shipment_id == shipmentId && d.document_type == docType && !d.is_replaced);

            if (existingActive != null)
            {
                existingActive.is_replaced = true;
                existingActive.attest_status = AttestStatus.Superseded;
                await _context.SaveChangesAsync();

                var supersedeOutbox = new LedgerOutbox
                {
                    id = Guid.NewGuid(),
                    aggregate_id = shipmentId,
                    event_type = LedgerOutboxEventType.SupersedeDocument,
                    entity_id = existingActive.id,
                    payload_json = JsonSerializer.Serialize(new
                    {
                        supersededByDocumentId = newDoc.id,
                        documentType = docType.ToString(),
                        shipmentId
                    }),
                    status = LedgerOutboxStatus.Pending,
                    retry_count = 0,
                    max_retries = 8,
                    next_retry_at = now.AddSeconds(5),
                    created_at = now
                };
                await _context.LedgerOutbox.AddAsync(supersedeOutbox);
                createdOutbox.Add(supersedeOutbox);
            }

            if (isPreLoadingDoc)
            {
                var shipment = await _context.Shipments.FirstOrDefaultAsync(s => s.id == shipmentId);
                if (shipment != null && shipment.status == ShipmentStatus.LoadingApproved)
                {
                    shipment.status = ShipmentStatus.Created;
                    shipment.loading_approved_at = null;
                    shipment.loading_approved_by = null;

                    var resetOutbox = new LedgerOutbox
                    {
                        id = Guid.NewGuid(),
                        aggregate_id = shipmentId,
                        event_type = LedgerOutboxEventType.ResetShipmentLoadingApproval,
                        entity_id = shipmentId,
                        payload_json = JsonSerializer.Serialize(new
                        {
                            reason = $"Pre-loading document {docType} replaced."
                        }),
                        status = LedgerOutboxStatus.Pending,
                        retry_count = 0,
                        max_retries = 8,
                        next_retry_at = now.AddSeconds(5),
                        created_at = now
                    };
                    await _context.LedgerOutbox.AddAsync(resetOutbox);
                    createdOutbox.Add(resetOutbox);
                }
            }

            await _context.Documents.AddAsync(newDoc);

            var checklistRow = await _context.ShipmentDocuments
                .FirstOrDefaultAsync(sd => sd.shipment_id == shipmentId && sd.document_type == docType);

            var targetChecklistStatus = isAnchoredLc ? ChecklistStatus.Attested : ChecklistStatus.Uploaded;
            if (checklistRow == null)
            {
                checklistRow = new ShipmentDocument
                {
                    id = Guid.NewGuid(),
                    shipment_id = shipmentId,
                    document_type = docType,
                    status = targetChecklistStatus,
                    document_id = newDoc.id
                };
                await _context.ShipmentDocuments.AddAsync(checklistRow);
            }
            else
            {
                checklistRow.document_id = newDoc.id;
                checklistRow.status = targetChecklistStatus;
            }

            var outboxEventType = isAnchoredLc
                ? LedgerOutboxEventType.AnchorLC
                : LedgerOutboxEventType.RegisterDocument;

            var primaryOutbox = new LedgerOutbox
            {
                id = Guid.NewGuid(),
                aggregate_id = shipmentId,
                event_type = outboxEventType,
                entity_id = newDoc.id,
                payload_json = JsonSerializer.Serialize(new
                {
                    shipmentId = newDoc.shipment_id,
                    documentType = newDoc.document_type.ToString(),
                    fileHash = newDoc.file_hash,
                    dataHash = newDoc.data_hash,
                    uploadedBy = newDoc.uploaded_by
                }),
                status = LedgerOutboxStatus.Pending,
                retry_count = 0,
                max_retries = 8,
                next_retry_at = now.AddSeconds(5),
                created_at = now
            };
            await _context.LedgerOutbox.AddAsync(primaryOutbox);
            createdOutbox.Add(primaryOutbox);

            if (siblingDiscrepancies != null && siblingDiscrepancies.Count > 0)
            {
                var siblingIds = siblingDiscrepancies.Keys.ToList();
                var siblings = await _context.Documents
                    .Where(d => siblingIds.Contains(d.id) && !d.is_replaced)
                    .ToListAsync();

                foreach (var sib in siblings)
                {
                    if (!siblingDiscrepancies.TryGetValue(sib.id, out var messages) || messages.Count == 0)
                    {
                        continue;
                    }

                    sib.precheck_status = PrecheckStatus.Failed;
                    sib.system_data_matched = false;
                    sib.requires_manual_review = true;

                    var existing = sib.discrepancy_summary ?? string.Empty;
                    var toAppend = messages.Where(m => !existing.Contains(m, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (toAppend.Count > 0)
                    {
                        var combined = string.IsNullOrWhiteSpace(existing)
                            ? string.Join(" ", toAppend)
                            : $"{existing.TrimEnd()} {string.Join(" ", toAppend)}";
                        sib.discrepancy_summary = combined.Length > 495 ? combined[..495] + "..." : combined;
                        sib.content_check_note = sib.discrepancy_summary;
                    }
                }
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return createdOutbox;
        }

        public async Task AddOutboxAsync(LedgerOutbox item)
        {
            await _context.LedgerOutbox.AddAsync(item);
        }

        public async Task AddVerificationAsync(DocumentVerification verification)
        {
            await _context.DocumentVerifications.AddAsync(verification);
        }

        public void SetOriginalRowVersion(Document document, byte[] rowVersion)
        {
            _context.Entry(document).Property(d => d.row_version).OriginalValue = rowVersion;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
