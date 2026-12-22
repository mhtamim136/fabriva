using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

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

        public async Task SaveUploadedDocumentWithReplacementAsync(Guid shipmentId, DocumentType docType, Document newDoc)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();

            var existingActive = await _context.Documents
                .FirstOrDefaultAsync(d => d.shipment_id == shipmentId && d.document_type == docType && !d.is_replaced);

            if (existingActive != null)
            {
                // Save replacement flag before inserting new active row due to filtered unique index
                existingActive.is_replaced = true;
                await _context.SaveChangesAsync();
            }

            await _context.Documents.AddAsync(newDoc);

            var checklistRow = await _context.ShipmentDocuments
                .FirstOrDefaultAsync(sd => sd.shipment_id == shipmentId && sd.document_type == docType);

            if (checklistRow == null)
            {
                checklistRow = new ShipmentDocument
                {
                    id = Guid.NewGuid(),
                    shipment_id = shipmentId,
                    document_type = docType,
                    status = ChecklistStatus.Uploaded,
                    document_id = newDoc.id
                };
                await _context.ShipmentDocuments.AddAsync(checklistRow);
            }
            else
            {
                checklistRow.document_id = newDoc.id;
                checklistRow.status = ChecklistStatus.Uploaded;
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task AddVerificationAsync(DocumentVerification verification)
        {
            await _context.DocumentVerifications.AddAsync(verification);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
