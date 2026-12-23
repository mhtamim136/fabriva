using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Documents;
using ExportDocTrackerPlatform.DAL.External;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using System.Security.Cryptography;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class DocumentService : IDocumentService
    {
        private const long MaxFileBytes = 10 * 1024 * 1024;
        private static readonly byte[] PdfMagicBytes = { 0x25, 0x50, 0x44, 0x46, 0x2D };

        private readonly IDocumentRepository _documentRepository;
        private readonly IShipmentRepository _shipmentRepository;
        private readonly IBankRepository _bankRepository;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IBuyerAccessService _buyerAccessService;
        private readonly ILedgerService _ledgerService;
        private readonly IDocumentStorageService _documentStorageService;
        private readonly ILedgerOutboxService _outboxService;
        private readonly IPdfTextExtractor _pdfTextExtractor;
        private readonly IDocumentContentValidator _contentValidator;
        private readonly IReferencePriceAnomalyService _priceAnomalyService;

        public DocumentService(
            IDocumentRepository documentRepository,
            IShipmentRepository shipmentRepository,
            IBankRepository bankRepository,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IBuyerAccessService buyerAccessService,
            ILedgerService ledgerService,
            IDocumentStorageService documentStorageService,
            ILedgerOutboxService outboxService,
            IPdfTextExtractor pdfTextExtractor,
            IDocumentContentValidator contentValidator,
            IReferencePriceAnomalyService priceAnomalyService)
        {
            _documentRepository = documentRepository;
            _shipmentRepository = shipmentRepository;
            _bankRepository = bankRepository;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _buyerAccessService = buyerAccessService;
            _ledgerService = ledgerService;
            _documentStorageService = documentStorageService;
            _outboxService = outboxService;
            _pdfTextExtractor = pdfTextExtractor;
            _contentValidator = contentValidator;
            _priceAnomalyService = priceAnomalyService;
        }

        public async Task<ServiceResult<DocumentDto>> UploadAsync(Guid shipmentId, UploadDocumentDto dto, string? rawDocumentType)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            if (!string.IsNullOrWhiteSpace(rawDocumentType) && int.TryParse(rawDocumentType.Trim(), out _))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Document type must be a valid string name (LC, CommercialInvoice, PackingList, BillOfLading, CertificateOfOrigin).");
            }

            if (!dto.document_type.HasValue || !Enum.IsDefined(typeof(DocumentType), dto.document_type.Value))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid document type.");
            }

            var docType = dto.document_type.Value;
            if (docType == DocumentType.LC)
            {
                return ServiceResult<DocumentDto>.Fail(
                    ServiceStatusCodes.Forbidden,
                    "Forbidden: exporters cannot upload the Letter of Credit. The assigned advising bank must anchor structured LC terms and PDF via POST /api/shipments/{id}/lc.");
            }
            var file = dto.file;

            if (file == null || file.Length == 0)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "PDF file is required and cannot be empty.");
            }

            if (file.Length > MaxFileBytes)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "File size must not exceed 10 MB.");
            }

            var safeFileName = Path.GetFileName(file.FileName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(safeFileName) || !safeFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Only .pdf files are allowed.");
            }

            if (safeFileName.Length > 255)
            {
                safeFileName = safeFileName[..255];
            }

            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(shipmentId, asNoTracking: true);
            if (shipment == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserMutateOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only upload documents for your own shipments.");
            }

            if (shipment.status == ShipmentStatus.Dispatched || shipment.status == ShipmentStatus.Delivered)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot upload or replace documents after a shipment has been dispatched.");
            }

            string fileHash;
            await using (var readStream = file.OpenReadStream())
            {
                if (file.Length < PdfMagicBytes.Length)
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid PDF file: file is too small.");
                }

                var header = new byte[PdfMagicBytes.Length];
                var totalRead = 0;
                while (totalRead < header.Length)
                {
                    var bytesRead = await readStream.ReadAsync(header.AsMemory(totalRead, header.Length - totalRead));
                    if (bytesRead == 0)
                    {
                        break;
                    }
                    totalRead += bytesRead;
                }

                if (totalRead < PdfMagicBytes.Length || !header.SequenceEqual(PdfMagicBytes))
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Only valid PDF files (%PDF-) are allowed.");
                }

                if (readStream.CanSeek)
                {
                    readStream.Position = 0;
                    var hashBytes = await SHA256.HashDataAsync(readStream);
                    fileHash = Convert.ToHexStringLower(hashBytes);
                }
                else
                {
                    await using var hashStream = file.OpenReadStream();
                    var hashBytes = await SHA256.HashDataAsync(hashStream);
                    fileHash = Convert.ToHexStringLower(hashBytes);
                }
            }

            var extractedText = _pdfTextExtractor.ExtractNormalizedText(file.OpenReadStream);
            var otherShipmentsTotal = await _shipmentRepository.GetTotalAmountForOrderAsync(shipment.export_order_id, excludeShipmentId: shipment.id);
            var contentCheck = _contentValidator.Validate(docType, shipment, extractedText, otherShipmentsTotal);
            var metrics = _contentValidator.ExtractMetrics(docType, extractedText);
            List<CrossDocMismatch> crossDocDetailed = [];
            if (docType is DocumentType.CommercialInvoice or DocumentType.PackingList or DocumentType.BillOfLading)
            {
                var existingShipmentDocs = await _documentRepository.GetByShipmentIdOrderedAsync(shipmentId);
                crossDocDetailed = _contentValidator.CompareCrossDocumentMetricsDetailed(docType, metrics, existingShipmentDocs);
            }
            var crossDocMismatches = crossDocDetailed.Select(m => m.Message).ToList();
            var siblingDiscrepancies = crossDocDetailed
                .GroupBy(m => m.SiblingDocumentId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Message).Distinct().ToList());

            PrecheckStatus precheckStatus;
            bool systemDataMatched;
            string? discrepancySummary = null;
            string? contentNote;
            bool requiresManualReview;

            var allDiscrepancies = new List<string>();
            if (!contentCheck.IsValid && !string.IsNullOrWhiteSpace(contentCheck.ErrorMessage))
            {
                allDiscrepancies.Add(contentCheck.ErrorMessage);
            }
            allDiscrepancies.AddRange(crossDocMismatches);

            if (docType == DocumentType.CommercialInvoice)
            {
                var invoiceTotal = DocumentContentValidator.TryExtractLabeledTotal(extractedText, out var parsedTotal)
                    ? parsedTotal
                    : (shipment.shipment_amount ?? shipment.lc_amount ?? shipment.ExportOrder?.total_amount);
                var priceAnomaly = _priceAnomalyService.CheckInvoiceAnomaly(
                    extractedText,
                    shipment.ExportOrder?.Buyer?.country,
                    invoiceTotal,
                    metrics.QuantityPcs ?? shipment.ExportOrder?.quantity);
                if (!string.IsNullOrWhiteSpace(priceAnomaly))
                {
                    allDiscrepancies.Add(priceAnomaly);
                }
            }

            if (allDiscrepancies.Count > 0)
            {
                // Discrepancies do NOT reject upload with 400; log for Bank/Admin review or Buyer waiver.
                precheckStatus = PrecheckStatus.Failed;
                systemDataMatched = false;
                var joined = string.Join(" ", allDiscrepancies);
                discrepancySummary = joined.Length > 495 ? joined[..495] + "..." : joined;
                contentNote = discrepancySummary;
                requiresManualReview = true;
            }
            else if (contentCheck.RequiresManualReview)
            {
                precheckStatus = PrecheckStatus.NeedsReview;
                systemDataMatched = false;
                contentNote = contentCheck.Note;
                requiresManualReview = true;
            }
            else
            {
                precheckStatus = PrecheckStatus.Passed;
                systemDataMatched = true;
                contentNote = contentCheck.Note;
                requiresManualReview = false;
            }

            var docId = Guid.NewGuid();
            var relativePath = await _documentStorageService.SavePdfAsync(shipmentId, docId, file.OpenReadStream);

            var (docCanonicalJson, docDataHash) = CanonicalJsonHasher.HashObject(new Dictionary<string, object?>
            {
                ["documentId"] = docId.ToString(),
                ["documentType"] = docType.ToString(),
                ["fileHash"] = fileHash,
                ["orderNumber"] = shipment.ExportOrder?.order_number ?? string.Empty,
                ["shipmentAmount"] = shipment.shipment_amount?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "",
                ["shipmentNumber"] = shipment.shipment_number
            });

            var newDoc = new Document
            {
                id = docId,
                shipment_id = shipmentId,
                document_type = docType,
                file_name = safeFileName,
                file_path = relativePath,
                file_hash = fileHash,
                data_hash = docDataHash,
                canonical_data_json = docCanonicalJson,
                uploaded_by = currentUser.id,
                uploaded_at = DateTime.UtcNow,
                ledger_status = LedgerStatus.Pending,
                attest_status = AttestStatus.Pending,
                precheck_status = precheckStatus,
                system_data_matched = systemDataMatched,
                discrepancy_summary = discrepancySummary,
                is_replaced = false,
                requires_manual_review = requiresManualReview,
                content_check_note = contentNote,
                extracted_quantity_pcs = metrics.QuantityPcs,
                extracted_cartons = metrics.Cartons,
                extracted_net_weight_kg = metrics.NetWeightKg,
                extracted_gross_weight_kg = metrics.GrossWeightKg
            };

            var isPreLoadingDoc = ShipmentService.PreLoadingDocTypes.Contains(docType);
            try
            {
                await _documentRepository.SaveUploadedDocumentWithReplacementAsync(
                    shipmentId,
                    docType,
                    newDoc,
                    isPreLoadingDoc,
                    isAnchoredLc: false,
                    siblingDiscrepancies: siblingDiscrepancies);
            }
            catch
            {
                await _documentStorageService.DeleteIfExistsAsync(relativePath);
                throw;
            }

            var ledgerRes = await _ledgerService.RegisterDocumentAsync(
                newDoc.id,
                newDoc.shipment_id,
                newDoc.document_type,
                newDoc.file_hash,
                newDoc.uploaded_by,
                newDoc.data_hash);

            if (ledgerRes.IsSuccess && !string.IsNullOrWhiteSpace(ledgerRes.TxId))
            {
                newDoc.ledger_tx_id = ledgerRes.TxId;
                newDoc.ledger_status = LedgerStatus.Registered;
                await _documentRepository.SaveChangesAsync();
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.RegisterDocument, newDoc.id);
            }

            var uploadMessage = precheckStatus == PrecheckStatus.Failed
                ? (ledgerRes.IsSuccess
                    ? "Document uploaded and recorded on ledger, but pre-check found discrepancies. Approval is blocked until the buyer waives the discrepancy or a corrected PDF is uploaded."
                    : "Document uploaded with pre-check discrepancies (ledger sync queued). Approval is blocked until the buyer waives the discrepancy or a corrected PDF is uploaded.")
                : (ledgerRes.IsSuccess
                    ? "Document uploaded and registered on ledger."
                    : "Document uploaded (ledger offline fallback: queued for sync).");

            return ServiceResult<DocumentDto>.Success(
                _mapper.Map<DocumentDto>(newDoc),
                ServiceStatusCodes.Created,
                uploadMessage);
        }

        public async Task<ServiceResult<DocumentDto>> AnchorLcAsync(Guid shipmentId, AnchorLcDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (currentUser.role != UserRole.Bank)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only the assigned advising bank can anchor an LC.");
            }

            var lcNumber = dto.lc_number.Trim();
            if (lcNumber.Length < 3)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "LC number must be at least 3 characters.");
            }
            if (!dto.lc_amount.HasValue || dto.lc_amount.Value <= 0)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "LC amount must be greater than 0.");
            }
            if (!dto.lc_expiry_date.HasValue || dto.lc_expiry_date.Value.Date < DateTime.UtcNow.Date)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "LC expiry date must be today or in the future.");
            }

            var file = dto.file;
            if (file == null || file.Length == 0 || file.Length > MaxFileBytes)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Valid LC PDF file (max 10 MB) is required.");
            }

            var safeFileName = Path.GetFileName(file.FileName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(safeFileName) || !safeFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Only .pdf files are allowed.");
            }

            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(shipmentId, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }
            if (shipment.status == ShipmentStatus.Dispatched || shipment.status == ShipmentStatus.Delivered)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot anchor LC after shipment has been dispatched.");
            }

            var assignedBankId = shipment.ExportOrder?.advising_bank_id;
            if (!assignedBankId.HasValue)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: no advising bank is assigned to this export order.");
            }
            var currentBank = await _bankRepository.GetByUserIdAsync(currentUser.id, asNoTracking: true);
            if (currentBank == null || currentBank.id != assignedBankId.Value)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only the advising bank assigned to this export order can anchor its LC.");
            }

            string fileHash;
            await using (var readStream = file.OpenReadStream())
            {
                if (file.Length < PdfMagicBytes.Length)
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid PDF file.");
                }
                var header = new byte[PdfMagicBytes.Length];
                var read = await readStream.ReadAsync(header.AsMemory(0, header.Length));
                if (read < header.Length || !header.SequenceEqual(PdfMagicBytes))
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Only valid PDF files (%PDF-) are allowed.");
                }
                if (readStream.CanSeek)
                {
                    readStream.Position = 0;
                    fileHash = Convert.ToHexStringLower(await SHA256.HashDataAsync(readStream));
                }
                else
                {
                    await using var hashStream = file.OpenReadStream();
                    fileHash = Convert.ToHexStringLower(await SHA256.HashDataAsync(hashStream));
                }
            }

            var currency = string.IsNullOrWhiteSpace(dto.lc_currency) ? "USD" : dto.lc_currency.Trim().ToUpperInvariant();
            var docId = Guid.NewGuid();
            var expiryUtc = DateTime.SpecifyKind(dto.lc_expiry_date.Value.Date, DateTimeKind.Utc);
            var (canonicalJson, dataHash) = CanonicalJsonHasher.HashObject(new Dictionary<string, object?>
            {
                ["advisingBankBic"] = currentBank.swift_bic,
                ["currency"] = currency,
                ["expiryDate"] = expiryUtc.ToString("yyyy-MM-dd"),
                ["fileHash"] = fileHash,
                ["lcAmount"] = dto.lc_amount.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["lcNumber"] = lcNumber,
                ["orderNumber"] = shipment.ExportOrder?.order_number ?? string.Empty,
                ["partialShipmentAllowed"] = dto.partial_shipment_allowed,
                ["shipmentId"] = shipment.id.ToString()
            });

            var relativePath = await _documentStorageService.SavePdfAsync(shipmentId, docId, file.OpenReadStream);
            var now = DateTime.UtcNow;

            var newDoc = new Document
            {
                id = docId,
                shipment_id = shipmentId,
                document_type = DocumentType.LC,
                file_name = safeFileName,
                file_path = relativePath,
                file_hash = fileHash,
                data_hash = dataHash,
                canonical_data_json = canonicalJson,
                uploaded_by = currentUser.id,
                uploaded_at = now,
                ledger_status = LedgerStatus.Pending,
                attest_status = AttestStatus.Attested,
                attested_by = currentUser.id,
                attested_at = now,
                precheck_status = PrecheckStatus.Passed,
                system_data_matched = true,
                requires_manual_review = false,
                content_check_note = $"Bank-anchored LC {lcNumber} ({currency} {dto.lc_amount.Value:N2}, exp {expiryUtc:yyyy-MM-dd})."
            };

            shipment.lc_number = lcNumber;
            shipment.lc_amount = dto.lc_amount.Value;
            shipment.lc_currency = currency;
            shipment.lc_expiry_date = expiryUtc;
            shipment.lc_partial_shipment_allowed = dto.partial_shipment_allowed;
            shipment.lc_anchored_by = currentUser.id;
            shipment.lc_anchored_at = now;
            shipment.lc_data_hash = dataHash;

            try
            {
                await _documentRepository.SaveUploadedDocumentWithReplacementAsync(
                    shipmentId,
                    DocumentType.LC,
                    newDoc,
                    isPreLoadingDoc: true,
                    isAnchoredLc: true);
            }
            catch
            {
                await _documentStorageService.DeleteIfExistsAsync(relativePath);
                throw;
            }

            var anchorRes = await _ledgerService.AnchorLCAsync(newDoc.id, newDoc.shipment_id, newDoc.file_hash, dataHash, currentUser.id);
            if (anchorRes.IsSuccess && !string.IsNullOrWhiteSpace(anchorRes.TxId))
            {
                newDoc.ledger_tx_id = anchorRes.TxId;
                newDoc.attest_tx_id = anchorRes.TxId;
                newDoc.ledger_status = LedgerStatus.Registered;
                await _documentRepository.SaveChangesAsync();
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.AnchorLC, newDoc.id);
            }

            return ServiceResult<DocumentDto>.Success(
                _mapper.Map<DocumentDto>(newDoc),
                ServiceStatusCodes.Created,
                anchorRes.IsSuccess
                    ? "LC terms and PDF anchored on Hyperledger Fabric ledger."
                    : "LC anchored in SQL (queued for automatic ledger sync).");
        }

        public async Task<ServiceResult<PagedResultDto<DocumentDto>>> GetReviewQueueAsync(int page = 1, int pageSize = 20)
        {
            var (p, ps) = PaginationHelper.Normalize(page, pageSize);
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<PagedResultDto<DocumentDto>>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? bankId = null;
            Guid? buyerId = null;
            if (currentUser.role == UserRole.Bank)
            {
                bankId = await _buyerAccessService.GetLinkedBankIdAsync();
            }
            else if (currentUser.role == UserRole.Buyer)
            {
                buyerId = await _buyerAccessService.GetLinkedBuyerIdAsync();
            }

            var (docs, totalCount) = await _documentRepository.GetPagedReviewQueueAsync(currentUser.role, bankId, buyerId, p, ps);
            var dtos = _mapper.Map<List<DocumentDto>>(docs);
            return ServiceResult<PagedResultDto<DocumentDto>>.Success(PaginationHelper.Create(dtos, p, ps, totalCount));
        }

        public async Task<ServiceResult<DocumentDto>> WaiveDiscrepancyAsync(Guid documentId, WaiveDiscrepancyDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (currentUser.role != UserRole.Buyer)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only the buyer can waive document discrepancies.");
            }
            if (string.IsNullOrWhiteSpace(dto.note) || dto.note.Trim().Length < 5)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Waiver note must be at least 5 characters.");
            }

            var doc = await _documentRepository.GetByIdForAttestAsync(documentId);
            if (doc == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.NotFound, "Document not found.");
            }
            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(doc.Shipment!.ExportOrder!))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only waive discrepancies for your own orders.");
            }
            var rvCheck = RowVersionHelper.Validate(dto.row_version, doc.row_version);
            if (!rvCheck.IsValid)
            {
                return ServiceResult<DocumentDto>.Fail(rvCheck.StatusCode, rvCheck.Message!);
            }
            _documentRepository.SetOriginalRowVersion(doc, rvCheck.Bytes!);
            if (doc.is_replaced)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot waive a replaced document.");
            }
            if (doc.Shipment.status == ShipmentStatus.Dispatched || doc.Shipment.status == ShipmentStatus.Delivered)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot waive discrepancies after shipment dispatch.");
            }
            if (doc.precheck_status != PrecheckStatus.Failed)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Only documents with a Failed pre-check discrepancy can be waived.");
            }

            doc.waived_by_buyer = true;
            doc.waived_by_user_id = currentUser.id;
            doc.waived_at = DateTime.UtcNow;
            doc.waiver_note = dto.note.Trim();
            await _documentRepository.SaveChangesAsync();

            return ServiceResult<DocumentDto>.Success(_mapper.Map<DocumentDto>(doc), ServiceStatusCodes.Ok, "Discrepancy waived by buyer. Authority may now attest this document.");
        }

        public async Task<ServiceResult<List<DocumentDto>>> GetByShipmentAsync(Guid shipmentId)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(shipmentId, asNoTracking: true);
            if (shipment == null)
            {
                return ServiceResult<List<DocumentDto>>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<List<DocumentDto>>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you do not have access to documents for this shipment.");
            }

            var docs = await _documentRepository.GetByShipmentIdOrderedAsync(shipmentId);
            return ServiceResult<List<DocumentDto>>.Success(_mapper.Map<List<DocumentDto>>(docs));
        }

        public async Task<ServiceResult<DocumentDto>> GetByIdAsync(Guid documentId)
        {
            var authResult = await GetAuthorizedDocumentAsync(documentId);
            if (!authResult.IsSuccess)
            {
                return ServiceResult<DocumentDto>.Fail(authResult.StatusCode, authResult.Message!);
            }

            return ServiceResult<DocumentDto>.Success(_mapper.Map<DocumentDto>(authResult.Data!));
        }

        public async Task<ServiceResult<DocumentFileDto>> GetFileAsync(Guid documentId)
        {
            var authResult = await GetAuthorizedDocumentAsync(documentId);
            if (!authResult.IsSuccess)
            {
                return ServiceResult<DocumentFileDto>.Fail(authResult.StatusCode, authResult.Message!);
            }

            var document = authResult.Data!;
            var stream = await _documentStorageService.OpenReadAsync(document.file_path);
            if (stream == null)
            {
                return ServiceResult<DocumentFileDto>.Fail(ServiceStatusCodes.NotFound, "Document file not found.");
            }

            return ServiceResult<DocumentFileDto>.Success(new DocumentFileDto
            {
                Content = stream,
                FileName = document.file_name
            });
        }

        private async Task<ServiceResult<Document>> GetAuthorizedDocumentAsync(Guid documentId)
        {
            var document = await _documentRepository.GetByIdWithShipmentOrderAsync(documentId, asNoTracking: true);
            if (document == null)
            {
                return ServiceResult<Document>.Fail(ServiceStatusCodes.NotFound, "Document not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(document.Shipment!.ExportOrder!))
            {
                return ServiceResult<Document>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you do not have access to this document.");
            }

            return ServiceResult<Document>.Success(document);
        }

        public async Task<ServiceResult<DocumentDto>> AttestAsync(Guid documentId, AttestDocumentDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            if (!dto.decision.HasValue
                || !Enum.IsDefined(typeof(AttestStatus), dto.decision.Value)
                || dto.decision.Value == AttestStatus.Pending)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Decision must be Attested or Rejected.");
            }

            var doc = await _documentRepository.GetByIdForAttestAsync(documentId);
            if (doc == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.NotFound, "Document not found.");
            }

            var rvCheck = RowVersionHelper.Validate(dto.row_version, doc.row_version);
            if (!rvCheck.IsValid)
            {
                return ServiceResult<DocumentDto>.Fail(rvCheck.StatusCode, rvCheck.Message!);
            }
            _documentRepository.SetOriginalRowVersion(doc, rvCheck.Bytes!);

            if (doc.is_replaced)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot attest a replaced document. Please attest the latest active document.");
            }

            if (doc.Shipment!.status == ShipmentStatus.Dispatched || doc.Shipment.status == ShipmentStatus.Delivered)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot attest or reject documents after a shipment has been dispatched.");
            }

            // UCP 600 role alignment matching Chaincode v3.0:
            // Bank (assigned advising bank): LC, CommercialInvoice, PackingList
            // Admin (Port Authority): BillOfLading, CertificateOfOrigin
            var bankAttestedDoc = doc.document_type is DocumentType.LC or DocumentType.CommercialInvoice or DocumentType.PackingList;
            if (bankAttestedDoc)
            {
                if (currentUser.role != UserRole.Bank)
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, $"Forbidden: only the assigned Bank can attest or reject {doc.document_type} documents.");
                }

                var assignedBankId = doc.Shipment.ExportOrder?.advising_bank_id;
                if (!assignedBankId.HasValue)
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: no advising bank is assigned to this export order.");
                }

                var currentBank = await _bankRepository.GetByUserIdAsync(currentUser.id, asNoTracking: true);
                if (currentBank == null || currentBank.id != assignedBankId.Value)
                {
                    return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, $"Forbidden: only the advising bank assigned to this export order can attest or reject its {doc.document_type}.");
                }
            }
            else if (currentUser.role != UserRole.Admin)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, $"Forbidden: only Admin (Port Authority) can attest or reject {doc.document_type} documents.");
            }

            var decision = dto.decision.Value;
            if (decision == AttestStatus.Superseded)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "Decision must be Attested or Rejected.");
            }
            if (decision == AttestStatus.Rejected && string.IsNullOrWhiteSpace(dto.reason))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.BadRequest, "A rejection reason is required when rejecting a document.");
            }
            if (decision == AttestStatus.Attested && doc.precheck_status == PrecheckStatus.Failed && !doc.waived_by_buyer)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Document has unresolved pre-check discrepancies. Reject it or wait for a Buyer waiver before attesting.");
            }
            if (doc.attest_status == AttestStatus.Attested && decision == AttestStatus.Attested)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Document has already been attested.");
            }

            doc.attest_status = decision;
            doc.attested_by = currentUser.id;
            doc.attested_at = DateTime.UtcNow;
            doc.rejection_reason = decision == AttestStatus.Rejected ? dto.reason!.Trim() : null;

            var checklistRow = doc.Shipment.ShipmentDocuments
                .FirstOrDefault(sd => sd.document_type == doc.document_type && sd.document_id == doc.id);

            if (checklistRow != null)
            {
                checklistRow.status = decision == AttestStatus.Attested
                    ? ChecklistStatus.Attested
                    : ChecklistStatus.Uploaded;
            }

            var resetLoading = false;
            if (decision == AttestStatus.Rejected
                && doc.Shipment.status == ShipmentStatus.LoadingApproved
                && ShipmentService.PreLoadingDocTypes.Contains(doc.document_type))
            {
                doc.Shipment.status = ShipmentStatus.Created;
                doc.Shipment.loading_approved_at = null;
                doc.Shipment.loading_approved_by = null;
                resetLoading = true;
                await _documentRepository.AddOutboxAsync(_outboxService.BuildEntry(
                    LedgerOutboxEventType.ResetShipmentLoadingApproval,
                    doc.shipment_id,
                    doc.shipment_id,
                    System.Text.Json.JsonSerializer.Serialize(new { reason = $"Pre-loading document {doc.document_type} rejected." })));
            }

            if (decision == AttestStatus.Rejected)
            {
                await _documentRepository.AddOutboxAsync(_outboxService.BuildEntry(
                    LedgerOutboxEventType.RevokeDocument,
                    doc.shipment_id,
                    doc.id,
                    System.Text.Json.JsonSerializer.Serialize(new
                    {
                        revokedBy = currentUser.id,
                        role = currentUser.role.ToString(),
                        reason = doc.rejection_reason
                    })));
            }
            else
            {
                if (doc.ledger_status != LedgerStatus.Registered)
                {
                    await _documentRepository.AddOutboxAsync(_outboxService.BuildEntry(
                        LedgerOutboxEventType.RegisterDocument,
                        doc.shipment_id,
                        doc.id,
                        System.Text.Json.JsonSerializer.Serialize(new
                        {
                            shipmentId = doc.shipment_id,
                            documentType = doc.document_type.ToString(),
                            fileHash = doc.file_hash,
                            dataHash = doc.data_hash,
                            uploadedBy = doc.uploaded_by
                        })));
                }

                await _documentRepository.AddOutboxAsync(_outboxService.BuildEntry(
                    LedgerOutboxEventType.AttestDocument,
                    doc.shipment_id,
                    doc.id,
                    System.Text.Json.JsonSerializer.Serialize(new
                    {
                        attestedBy = currentUser.id,
                        role = currentUser.role.ToString()
                    })));
            }

            await _documentRepository.SaveChangesAsync();

            string message;
            if (decision == AttestStatus.Rejected)
            {
                var revokeRes = await _ledgerService.RevokeDocumentAsync(doc.id, currentUser.id, currentUser.role, doc.rejection_reason!);
                if (revokeRes.IsSuccess)
                {
                    await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.RevokeDocument, doc.id);
                }

                if (resetLoading)
                {
                    var resetRes = await _ledgerService.ResetShipmentLoadingApprovalAsync(doc.shipment_id, $"Pre-loading document {doc.document_type} rejected.");
                    if (resetRes.IsSuccess)
                    {
                        await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.ResetShipmentLoadingApproval, doc.shipment_id);
                    }
                    message = "Document rejected and shipment loading approval reset to Created.";
                }
                else
                {
                    message = "Document rejected. Checklist remains Uploaded until replaced or re-attested.";
                }
            }
            else
            {
                if (doc.ledger_status != LedgerStatus.Registered)
                {
                    var regRes = await _ledgerService.RegisterDocumentAsync(
                        doc.id,
                        doc.shipment_id,
                        doc.document_type,
                        doc.file_hash,
                        doc.uploaded_by,
                        doc.data_hash);

                    if (regRes.IsSuccess && !string.IsNullOrWhiteSpace(regRes.TxId))
                    {
                        doc.ledger_tx_id = regRes.TxId;
                        doc.ledger_status = LedgerStatus.Registered;
                        await _documentRepository.SaveChangesAsync();
                        await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.RegisterDocument, doc.id);
                    }
                }

                if (doc.ledger_status == LedgerStatus.Registered)
                {
                    var attestRes = await _ledgerService.AttestDocumentAsync(doc.id, currentUser.id, currentUser.role);
                    if (attestRes.IsSuccess && !string.IsNullOrWhiteSpace(attestRes.TxId))
                    {
                        doc.attest_tx_id = attestRes.TxId;
                        await _documentRepository.SaveChangesAsync();
                        await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.AttestDocument, doc.id);
                        message = "Document attested and recorded on ledger.";
                    }
                    else
                    {
                        message = "Document attested in SQL (queued for automatic ledger sync).";
                    }
                }
                else
                {
                    message = "Document attested in SQL (queued for automatic ledger sync).";
                }
            }

            return ServiceResult<DocumentDto>.Success(_mapper.Map<DocumentDto>(doc), ServiceStatusCodes.Ok, message);
        }

        public async Task<ServiceResult<VerifyDocumentResultDto>> VerifyAsync(Guid documentId, VerifyDocumentFormDto dto)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<VerifyDocumentResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            var file = dto.file;
            if (file == null || file.Length == 0)
            {
                return ServiceResult<VerifyDocumentResultDto>.Fail(ServiceStatusCodes.BadRequest, "File is required for verification.");
            }

            if (file.Length > MaxFileBytes)
            {
                return ServiceResult<VerifyDocumentResultDto>.Fail(ServiceStatusCodes.BadRequest, "File size must not exceed 10 MB.");
            }

            var doc = await _documentRepository.GetByIdWithShipmentOrderAsync(documentId, asNoTracking: true);
            if (doc == null)
            {
                return ServiceResult<VerifyDocumentResultDto>.Fail(ServiceStatusCodes.NotFound, "Document not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(doc.Shipment!.ExportOrder!))
            {
                return ServiceResult<VerifyDocumentResultDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you do not have access to verify this document.");
            }

            string computedHash;
            await using (var stream = file.OpenReadStream())
            {
                var hashBytes = await SHA256.HashDataAsync(stream);
                computedHash = Convert.ToHexStringLower(hashBytes);
            }

            LedgerVerifyResult? ledgerVerify = null;
            if (doc.ledger_status == LedgerStatus.Registered)
            {
                ledgerVerify = await _ledgerService.VerifyDocumentAsync(doc.id, computedHash);
            }

            bool hashMatches;
            bool attested;
            string? attestedBy;
            string source;
            string? ledgerResponse;

            if (ledgerVerify != null && ledgerVerify.IsSuccess)
            {
                source = "Ledger";
                hashMatches = string.Equals(ledgerVerify.Result, "MATCH", StringComparison.OrdinalIgnoreCase);
                attested = ledgerVerify.Attested && doc.attest_status == AttestStatus.Attested;
                attestedBy = attested ? ledgerVerify.AttestedBy : null;
                ledgerResponse = ledgerVerify.RawResponse;
            }
            else
            {
                source = "DatabaseFallback";
                hashMatches = string.Equals(computedHash, doc.file_hash, StringComparison.Ordinal);
                attested = doc.attest_status == AttestStatus.Attested;
                attestedBy = attested ? doc.attested_by?.ToString() : null;
                ledgerResponse = doc.ledger_status != LedgerStatus.Registered
                    ? $"FALLBACK (Document not yet registered on ledger: {doc.ledger_status}): hash_matches={hashMatches}, attested={attested}"
                    : $"FALLBACK ({ledgerVerify?.Error ?? "Ledger unavailable"}): hash_matches={hashMatches}, attested={attested}";
            }

            VerificationStatus status;
            string message;

            if (doc.is_replaced)
            {
                status = VerificationStatus.Superseded;
                message = "Superseded — this document version has been replaced by a newer upload.";
                attested = false;
                attestedBy = null;
            }
            else if (!hashMatches)
            {
                status = VerificationStatus.IntegrityMismatch;
                message = "Integrity mismatch — uploaded file hash does not match the recorded hash.";
            }
            else if (!attested)
            {
                status = VerificationStatus.NotAttested;
                message = "Hash matches, but document is not attested or has been revoked/rejected.";
            }
            else if (ledgerVerify != null && ledgerVerify.IsSuccess)
            {
                status = VerificationStatus.VerifiedOnLedger;
                message = "Verified on ledger — genuine and attested document.";
            }
            else
            {
                status = VerificationStatus.LedgerUnavailable_CacheOnly;
                message = "Ledger unavailable — SQL cache hash matches, but cryptographic ledger confirmation could not be completed.";
            }

            var verification = new DocumentVerification
            {
                id = Guid.NewGuid(),
                document_id = doc.id,
                hash = computedHash,
                status = status,
                verified_by = currentUser.id,
                verified_at = DateTime.UtcNow,
                ledger_response = ledgerResponse
            };

            await _documentRepository.AddVerificationAsync(verification);
            await _documentRepository.SaveChangesAsync();

            var resultDto = new VerifyDocumentResultDto
            {
                verification_id = verification.id,
                document_id = doc.id,
                document_type = doc.document_type,
                computed_hash = computedHash,
                hash_matches = hashMatches,
                attested = attested,
                attested_by = attestedBy,
                status = status,
                verification_source = source,
                message = message,
                verified_at = verification.verified_at
            };

            return ServiceResult<VerifyDocumentResultDto>.Success(resultDto, ServiceStatusCodes.Ok, message);
        }

        public async Task<ServiceResult<DocumentDto>> RetryLedgerAsync(Guid documentId)
        {
            var doc = await _documentRepository.GetByIdWithAttestedByAsync(documentId);
            if (doc == null)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.NotFound, "Document not found.");
            }

            if (doc.Shipment?.ExportOrder != null && !await _buyerAccessService.CanCurrentUserMutateOrderAsync(doc.Shipment.ExportOrder))
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only retry ledger sync for your own shipments.");
            }

            if (doc.is_replaced)
            {
                return ServiceResult<DocumentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot retry ledger sync for a replaced document.");
            }

            // Register (or anchor for LC) on ledger if needed
            if (doc.document_type == DocumentType.LC)
            {
                if (doc.ledger_status != LedgerStatus.Registered || string.IsNullOrWhiteSpace(doc.attest_tx_id))
                {
                    var anchorRes = await _ledgerService.AnchorLCAsync(
                        doc.id,
                        doc.shipment_id,
                        doc.file_hash,
                        doc.data_hash ?? string.Empty,
                        doc.attested_by ?? doc.uploaded_by);

                    if (!anchorRes.IsSuccess || string.IsNullOrWhiteSpace(anchorRes.TxId))
                    {
                        return ServiceResult<DocumentDto>.Fail(
                            ServiceStatusCodes.ServiceUnavailable,
                            $"Ledger gateway unavailable during LC anchor: {anchorRes.Error ?? "unknown error"}");
                    }

                    doc.ledger_tx_id = anchorRes.TxId;
                    doc.attest_tx_id = anchorRes.TxId;
                    doc.ledger_status = LedgerStatus.Registered;
                    await _documentRepository.SaveChangesAsync();
                    await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.AnchorLC, doc.id);
                    await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.RegisterDocument, doc.id);
                }
            }
            else if (doc.ledger_status != LedgerStatus.Registered)
            {
                var regRes = await _ledgerService.RegisterDocumentAsync(
                    doc.id,
                    doc.shipment_id,
                    doc.document_type,
                    doc.file_hash,
                    doc.uploaded_by,
                    doc.data_hash);

                if (!regRes.IsSuccess || string.IsNullOrWhiteSpace(regRes.TxId))
                {
                    return ServiceResult<DocumentDto>.Fail(
                        ServiceStatusCodes.ServiceUnavailable,
                        $"Ledger gateway unavailable during registration: {regRes.Error ?? "unknown error"}");
                }

                doc.ledger_tx_id = regRes.TxId;
                doc.ledger_status = LedgerStatus.Registered;
                await _documentRepository.SaveChangesAsync();
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.RegisterDocument, doc.id);
            }

            // Attest on ledger if SQL is already attested (non-LC; LC is attested via AnchorLCAsync above)
            if (doc.document_type != DocumentType.LC
                && doc.attest_status == AttestStatus.Attested
                && string.IsNullOrWhiteSpace(doc.attest_tx_id))
            {
                var issuerRole = doc.AttestedByUser?.role
                    ?? (doc.document_type is DocumentType.CommercialInvoice or DocumentType.PackingList
                        ? UserRole.Bank
                        : UserRole.Admin);
                var issuerId = doc.attested_by ?? doc.uploaded_by;

                var attestRes = await _ledgerService.AttestDocumentAsync(doc.id, issuerId, issuerRole);
                if (!attestRes.IsSuccess || string.IsNullOrWhiteSpace(attestRes.TxId))
                {
                    return ServiceResult<DocumentDto>.Fail(
                        ServiceStatusCodes.ServiceUnavailable,
                        $"Document registered on ledger, but attestation retry failed: {attestRes.Error ?? "unknown error"}");
                }

                doc.attest_tx_id = attestRes.TxId;
                await _documentRepository.SaveChangesAsync();
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.AttestDocument, doc.id);
            }

            return ServiceResult<DocumentDto>.Success(
                _mapper.Map<DocumentDto>(doc),
                ServiceStatusCodes.Ok,
                "Ledger synchronization verified.");
        }
    }
}
