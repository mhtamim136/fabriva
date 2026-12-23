using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Shipments;
using ExportDocTrackerPlatform.DAL.External;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using System.Text.Json;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class ShipmentService : IShipmentService
    {
        private readonly IShipmentRepository _shipmentRepository;
        private readonly IExportOrderRepository _exportOrderRepository;
        private readonly IDocumentRepository _documentRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IBuyerAccessService _buyerAccessService;
        private readonly ILedgerService _ledgerService;
        private readonly ILedgerOutboxService _outboxService;

        public ShipmentService(
            IShipmentRepository shipmentRepository,
            IExportOrderRepository exportOrderRepository,
            IDocumentRepository documentRepository,
            IUserRepository userRepository,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IBuyerAccessService buyerAccessService,
            ILedgerService ledgerService,
            ILedgerOutboxService outboxService)
        {
            _shipmentRepository = shipmentRepository;
            _exportOrderRepository = exportOrderRepository;
            _documentRepository = documentRepository;
            _userRepository = userRepository;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _buyerAccessService = buyerAccessService;
            _ledgerService = ledgerService;
            _outboxService = outboxService;
        }

        public async Task<ServiceResult<ShipmentDto>> CreateAsync(CreateShipmentDto dto)
        {
            var normalizedShipmentNo = dto.shipment_number.Trim();
            if (normalizedShipmentNo.Length < 3)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "Shipment number must be at least 3 non-whitespace characters.");
            }
            if (!dto.export_order_id.HasValue || dto.export_order_id.Value == Guid.Empty)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "Valid export_order_id is required.");
            }

            var order = await _exportOrderRepository.GetByIdWithBuyerAsync(dto.export_order_id.Value, asNoTracking: true);
            if (order == null)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.NotFound, "Export order not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserMutateOrderAsync(order))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only create shipments for your own export orders.");
            }

            if (order.status == OrderStatus.Delivered)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot create a shipment for an export order that is already Delivered.");
            }

            if (await _shipmentRepository.ExistsByShipmentNumberAsync(normalizedShipmentNo))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "A shipment with this shipment number already exists.");
            }

            var normalizedBl = string.IsNullOrWhiteSpace(dto.bl_number) ? null : dto.bl_number.Trim();
            if (normalizedBl != null && await _shipmentRepository.ExistsByBlNumberAsync(normalizedBl))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "A shipment with this BL number already exists.");
            }

            if (dto.shipment_amount.HasValue)
            {
                if (dto.shipment_amount.Value <= 0)
                {
                    return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "shipment_amount must be greater than 0.");
                }

                var existingTotal = await _shipmentRepository.GetTotalAmountForOrderAsync(order.id);
                if (existingTotal + dto.shipment_amount.Value > order.total_amount)
                {
                    return ServiceResult<ShipmentDto>.Fail(
                        ServiceStatusCodes.BadRequest,
                        $"Cumulative shipment amount ({existingTotal + dto.shipment_amount.Value:N2}) exceeds order total amount ({order.total_amount:N2}).");
                }
            }

            var shipment = _mapper.Map<Shipment>(dto);
            shipment.id = Guid.NewGuid();
            shipment.shipment_number = normalizedShipmentNo;
            shipment.bl_number = normalizedBl;
            shipment.vessel = string.IsNullOrWhiteSpace(dto.vessel) ? null : dto.vessel.Trim();
            shipment.port_of_loading = string.IsNullOrWhiteSpace(dto.port_of_loading) ? null : dto.port_of_loading.Trim();
            shipment.port_of_discharge = string.IsNullOrWhiteSpace(dto.port_of_discharge) ? null : dto.port_of_discharge.Trim();
            shipment.shipment_amount = dto.shipment_amount;
            shipment.status = ShipmentStatus.Created;

            foreach (var docType in Enum.GetValues<DocumentType>())
            {
                shipment.ShipmentDocuments.Add(new ShipmentDocument
                {
                    id = Guid.NewGuid(),
                    shipment_id = shipment.id,
                    document_type = docType,
                    status = ChecklistStatus.Pending,
                    document_id = null
                });
            }

            await _shipmentRepository.AddAsync(shipment);
            await _shipmentRepository.SaveChangesAsync();

            shipment.ExportOrder = order;
            return ServiceResult<ShipmentDto>.Success(_mapper.Map<ShipmentDto>(shipment), ServiceStatusCodes.Created, "Shipment and 5-document checklist created successfully.");
        }

        public async Task<ServiceResult<PagedResultDto<ShipmentDto>>> GetAllAsync(int page = 1, int pageSize = 20, string? search = null, ShipmentStatus? status = null)
        {
            var (p, ps) = PaginationHelper.Normalize(page, pageSize);
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<PagedResultDto<ShipmentDto>>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? buyerFilter = null;
            Guid? exporterFilter = null;
            Guid? bankFilter = null;
            if (currentUser.role == UserRole.Buyer)
            {
                var linkedBuyerId = await _buyerAccessService.GetLinkedBuyerIdAsync();
                if (!linkedBuyerId.HasValue)
                {
                    return ServiceResult<PagedResultDto<ShipmentDto>>.Success(PaginationHelper.Create(new List<ShipmentDto>(), p, ps, 0));
                }

                buyerFilter = linkedBuyerId.Value;
            }
            else if (currentUser.role == UserRole.Exporter)
            {
                exporterFilter = currentUser.id;
            }
            else if (currentUser.role == UserRole.Bank)
            {
                var linkedBankId = await _buyerAccessService.GetLinkedBankIdAsync();
                if (!linkedBankId.HasValue)
                {
                    return ServiceResult<PagedResultDto<ShipmentDto>>.Success(PaginationHelper.Create(new List<ShipmentDto>(), p, ps, 0));
                }

                bankFilter = linkedBankId.Value;
            }

            var (shipments, totalCount) = await _shipmentRepository.GetPagedShipmentsWithOrderAndChecklistAsync(p, ps, buyerFilter, exporterFilter, bankFilter, search, status);
            var dtos = _mapper.Map<List<ShipmentDto>>(shipments);
            return ServiceResult<PagedResultDto<ShipmentDto>>.Success(PaginationHelper.Create(dtos, p, ps, totalCount));
        }

        public async Task<ServiceResult<ShipmentDto>> GetByIdAsync(Guid id)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, asNoTracking: true);
            if (shipment == null)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you do not have access to this shipment.");
            }

            return ServiceResult<ShipmentDto>.Success(_mapper.Map<ShipmentDto>(shipment));
        }

        public async Task<ServiceResult<ShipmentDto>> UpdateAsync(Guid id, UpdateShipmentDto dto)
        {
            if (dto.status.HasValue)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "Shipment status cannot be updated via PUT; use /approve-loading, /dispatch, or /deliver endpoints.");
            }

            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, includeActiveDocs: true, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserMutateOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only update your own shipments.");
            }

            var rvCheck = RowVersionHelper.Validate(dto.row_version, shipment.row_version);
            if (!rvCheck.IsValid)
            {
                return ServiceResult<ShipmentDto>.Fail(rvCheck.StatusCode, rvCheck.Message!);
            }
            _shipmentRepository.SetOriginalRowVersion(shipment, rvCheck.Bytes!);

            if (shipment.status == ShipmentStatus.Dispatched || shipment.status == ShipmentStatus.Delivered)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot update shipment details after dispatch.");
            }

            var normalizedBl = string.IsNullOrWhiteSpace(dto.bl_number) ? null : dto.bl_number.Trim();
            var normalizedVessel = string.IsNullOrWhiteSpace(dto.vessel) ? null : dto.vessel.Trim();
            var normalizedPol = string.IsNullOrWhiteSpace(dto.port_of_loading) ? null : dto.port_of_loading.Trim();
            var normalizedPod = string.IsNullOrWhiteSpace(dto.port_of_discharge) ? null : dto.port_of_discharge.Trim();

            var blAttested = shipment.Documents.Any(d =>
                !d.is_replaced && d.document_type == DocumentType.BillOfLading && d.attest_status == AttestStatus.Attested);

            if (blAttested && !string.Equals(shipment.bl_number, normalizedBl, StringComparison.Ordinal))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot change bl_number after the Bill of Lading has been attested.");
            }

            var ciAttested = shipment.Documents.Any(d =>
                !d.is_replaced && d.document_type == DocumentType.CommercialInvoice && d.attest_status == AttestStatus.Attested);

            if (ciAttested && dto.shipment_amount != shipment.shipment_amount)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot change shipment_amount after the Commercial Invoice has been attested.");
            }

            if (dto.shipment_amount.HasValue)
            {
                if (dto.shipment_amount.Value <= 0)
                {
                    return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "shipment_amount must be greater than 0.");
                }

                var capAmount = shipment.lc_amount ?? shipment.ExportOrder!.total_amount;
                if (shipment.lc_amount.HasValue && shipment.lc_partial_shipment_allowed == false && dto.shipment_amount.Value != shipment.lc_amount.Value)
                {
                    return ServiceResult<ShipmentDto>.Fail(
                        ServiceStatusCodes.BadRequest,
                        $"Partial shipment is not allowed under this LC; shipment_amount must equal the LC amount ({shipment.lc_amount.Value:N2}).");
                }

                var otherTotal = await _shipmentRepository.GetTotalAmountForOrderAsync(shipment.export_order_id, excludeShipmentId: id);
                if (otherTotal + dto.shipment_amount.Value > capAmount)
                {
                    return ServiceResult<ShipmentDto>.Fail(
                        ServiceStatusCodes.BadRequest,
                        $"Cumulative shipment amount ({otherTotal + dto.shipment_amount.Value:N2}) exceeds LC/order limit ({capAmount:N2}).");
                }
            }

            if (shipment.status == ShipmentStatus.LoadingApproved)
            {
                var preLoadFieldChanged =
                    !string.Equals(shipment.vessel, normalizedVessel, StringComparison.Ordinal)
                    || !string.Equals(shipment.port_of_loading, normalizedPol, StringComparison.Ordinal)
                    || !string.Equals(shipment.port_of_discharge, normalizedPod, StringComparison.Ordinal)
                    || (dto.etd.HasValue && dto.etd != shipment.etd)
                    || dto.shipment_amount != shipment.shipment_amount;

                if (preLoadFieldChanged)
                {
                    return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot modify vessel, ports, ETD, or shipment_amount after loading has been approved. Only bl_number may be set prior to B/L attestation.");
                }
            }

            if (normalizedBl != null && await _shipmentRepository.ExistsByBlNumberAsync(normalizedBl, excludeShipmentId: id))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "A shipment with this BL number already exists.");
            }

            shipment.bl_number = normalizedBl;
            shipment.vessel = normalizedVessel;
            shipment.port_of_loading = normalizedPol;
            shipment.port_of_discharge = normalizedPod;
            shipment.shipment_amount = dto.shipment_amount;
            if (dto.etd.HasValue)
            {
                shipment.etd = dto.etd.Value;
            }

            await _shipmentRepository.SaveChangesAsync();

            return ServiceResult<ShipmentDto>.Success(_mapper.Map<ShipmentDto>(shipment), ServiceStatusCodes.Ok, "Shipment updated successfully.");
        }

        // UCP 600 alignment: CertificateOfOrigin & BillOfLading are post-loading / final dispatch gate documents.
        public static readonly DocumentType[] PreLoadingDocTypes =
        {
            DocumentType.LC,
            DocumentType.CommercialInvoice,
            DocumentType.PackingList
        };

        public async Task<ServiceResult<ApproveLoadingResultDto>> ApproveLoadingAsync(Guid id)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<ApproveLoadingResultDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, includeActiveDocs: true, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<ApproveLoadingResultDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserMutateOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<ApproveLoadingResultDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only approve loading for your own shipments.");
            }

            if (shipment.status != ShipmentStatus.Created)
            {
                return ServiceResult<ApproveLoadingResultDto>.Fail(
                    ServiceStatusCodes.BadRequest,
                    $"Loading approval is only allowed from Created status (current status: {shipment.status}).");
            }

            var missing = BuildMissingDocuments(shipment, PreLoadingDocTypes);
            if (missing.Count > 0)
            {
                var blocked = new ApproveLoadingResultDto
                {
                    shipment_id = shipment.id,
                    shipment_number = shipment.shipment_number,
                    loading_approved = false,
                    shipment_status = shipment.status,
                    message = $"Loading blocked: {missing.Count} pre-loading document(s) are not yet attested.",
                    missing_documents = missing
                };

                return new ServiceResult<ApproveLoadingResultDto>
                {
                    StatusCode = ServiceStatusCodes.BadRequest,
                    Data = blocked,
                    Message = blocked.message
                };
            }

            shipment.status = ShipmentStatus.LoadingApproved;
            shipment.loading_approved_at = DateTime.UtcNow;
            shipment.loading_approved_by = currentUser.id;
            if (shipment.ExportOrder != null && shipment.ExportOrder.status == OrderStatus.Pending)
            {
                shipment.ExportOrder.status = OrderStatus.InProduction;
            }

            var approveOutbox = _outboxService.BuildEntry(
                LedgerOutboxEventType.ApproveLoadingShipment,
                shipment.id,
                shipment.id,
                JsonSerializer.Serialize(new { status = ShipmentStatus.LoadingApproved.ToString() }));
            await _documentRepository.AddOutboxAsync(approveOutbox);
            await _shipmentRepository.SaveChangesAsync();

            var ledgerResult = await _ledgerService.UpdateShipmentStatusAsync(shipment.id, ShipmentStatus.LoadingApproved);
            if (ledgerResult.IsSuccess)
            {
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.ApproveLoadingShipment, shipment.id);
            }

            var okDto = new ApproveLoadingResultDto
            {
                shipment_id = shipment.id,
                shipment_number = shipment.shipment_number,
                loading_approved = true,
                shipment_status = shipment.status,
                loading_approved_at = shipment.loading_approved_at,
                ledger_tx_id = ledgerResult.TxId,
                message = ledgerResult.IsSuccess
                    ? "Loading clearance granted. Cargo may be loaded and Bill of Lading issued."
                    : "Loading clearance granted (queued for automatic ledger sync).",
                missing_documents = new List<MissingDocumentDto>()
            };

            return ServiceResult<ApproveLoadingResultDto>.Success(okDto, ServiceStatusCodes.Ok, okDto.message);
        }

        public async Task<ServiceResult<DispatchResultDto>> DispatchAsync(Guid id)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, includeActiveDocs: true, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<DispatchResultDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserMutateOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<DispatchResultDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only dispatch your own shipments.");
            }

            if (shipment.status == ShipmentStatus.Dispatched || shipment.status == ShipmentStatus.Delivered)
            {
                return ServiceResult<DispatchResultDto>.Fail(ServiceStatusCodes.BadRequest, "Shipment has already been dispatched.");
            }

            var missing = BuildMissingDocuments(shipment, Enum.GetValues<DocumentType>());
            if (shipment.status == ShipmentStatus.Created)
            {
                var blockedPreLoad = new DispatchResultDto
                {
                    shipment_id = shipment.id,
                    shipment_number = shipment.shipment_number,
                    dispatched = false,
                    shipment_status = shipment.status,
                    order_status = shipment.ExportOrder!.status,
                    message = missing.Count > 0
                        ? $"Dispatch blocked: approve loading first after the 3 pre-loading documents (LC, CommercialInvoice, PackingList) are attested ({missing.Count} document(s) pending)."
                        : "Loading approval required first (/approve-loading) before final dispatch.",
                    missing_documents = missing
                };

                return new ServiceResult<DispatchResultDto>
                {
                    StatusCode = ServiceStatusCodes.BadRequest,
                    Data = blockedPreLoad,
                    Message = blockedPreLoad.message
                };
            }

            if (missing.Count > 0)
            {
                var blocked = new DispatchResultDto
                {
                    shipment_id = shipment.id,
                    shipment_number = shipment.shipment_number,
                    dispatched = false,
                    shipment_status = shipment.status,
                    order_status = shipment.ExportOrder!.status,
                    message = $"Dispatch blocked: {missing.Count} required document(s) (including Bill of Lading) are not yet attested.",
                    missing_documents = missing
                };

                return new ServiceResult<DispatchResultDto>
                {
                    StatusCode = ServiceStatusCodes.BadRequest,
                    Data = blocked,
                    Message = blocked.message
                };
            }

            if (string.IsNullOrWhiteSpace(shipment.bl_number))
            {
                return ServiceResult<DispatchResultDto>.Fail(ServiceStatusCodes.BadRequest, "Bill of Lading number (bl_number) must be set on the shipment before final dispatch.");
            }

            shipment.status = ShipmentStatus.Dispatched;
            shipment.ExportOrder!.status = OrderStatus.Shipped;

            var dispatchOutbox = _outboxService.BuildEntry(
                LedgerOutboxEventType.DispatchShipment,
                shipment.id,
                shipment.id,
                JsonSerializer.Serialize(new { status = ShipmentStatus.Dispatched.ToString() }));
            await _documentRepository.AddOutboxAsync(dispatchOutbox);
            await _shipmentRepository.SaveChangesAsync();

            var ledgerResult = await _ledgerService.UpdateShipmentStatusAsync(shipment.id, ShipmentStatus.Dispatched);
            if (ledgerResult.IsSuccess)
            {
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.DispatchShipment, shipment.id);
            }

            var successDto = new DispatchResultDto
            {
                shipment_id = shipment.id,
                shipment_number = shipment.shipment_number,
                dispatched = true,
                shipment_status = shipment.status,
                order_status = shipment.ExportOrder.status,
                ledger_tx_id = ledgerResult.TxId,
                message = ledgerResult.IsSuccess
                    ? "Shipment dispatched and recorded on ledger."
                    : "Shipment dispatched (queued for automatic ledger sync).",
                missing_documents = new List<MissingDocumentDto>()
            };

            return ServiceResult<DispatchResultDto>.Success(successDto, ServiceStatusCodes.Ok, successDto.message);
        }

        private static List<MissingDocumentDto> BuildMissingDocuments(Shipment shipment, IEnumerable<DocumentType> requiredTypes)
        {
            var missing = new List<MissingDocumentDto>();
            foreach (var docType in requiredTypes)
            {
                var checklistRow = shipment.ShipmentDocuments.FirstOrDefault(sd => sd.document_type == docType);
                var activeDoc = checklistRow?.document_id != null
                    ? shipment.Documents.FirstOrDefault(d => d.id == checklistRow.document_id && !d.is_replaced)
                    : null;

                var isAttested = checklistRow != null
                    && checklistRow.status == ChecklistStatus.Attested
                    && activeDoc != null
                    && activeDoc.attest_status == AttestStatus.Attested;

                if (!isAttested)
                {
                    missing.Add(new MissingDocumentDto
                    {
                        document_type = docType,
                        checklist_status = checklistRow?.status ?? ChecklistStatus.Pending,
                        attest_status = activeDoc?.attest_status
                    });
                }
            }

            return missing;
        }

        public async Task<ServiceResult<ShipmentDto>> DeliverAsync(Guid id)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessBuyerAsync(shipment.ExportOrder!.buyer_id))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only confirm delivery for your own shipments.");
            }

            if (shipment.status != ShipmentStatus.Dispatched)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "Only a Dispatched shipment can be marked as Delivered.");
            }

            shipment.status = ShipmentStatus.Delivered;

            if (!await _shipmentRepository.HasUndeliveredSiblingsAsync(shipment.export_order_id, shipment.id))
            {
                shipment.ExportOrder.status = OrderStatus.Delivered;
            }

            var deliverOutbox = _outboxService.BuildEntry(
                LedgerOutboxEventType.DeliverShipment,
                shipment.id,
                shipment.id,
                JsonSerializer.Serialize(new { status = ShipmentStatus.Delivered.ToString() }));
            await _documentRepository.AddOutboxAsync(deliverOutbox);
            await _shipmentRepository.SaveChangesAsync();

            var deliverLedger = await _ledgerService.UpdateShipmentStatusAsync(shipment.id, ShipmentStatus.Delivered);
            if (deliverLedger.IsSuccess)
            {
                await _outboxService.MarkCompletedAsync(LedgerOutboxEventType.DeliverShipment, shipment.id);
            }

            return ServiceResult<ShipmentDto>.Success(_mapper.Map<ShipmentDto>(shipment), ServiceStatusCodes.Ok, "Shipment marked as Delivered.");
        }

        public async Task<ServiceResult<ShipmentHistoryDto>> GetHistoryAsync(Guid id)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, includeAllDocsWithVerifications: true, asNoTracking: true);
            if (shipment == null)
            {
                return ServiceResult<ShipmentHistoryDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessOrderAsync(shipment.ExportOrder!))
            {
                return ServiceResult<ShipmentHistoryDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you do not have access to this shipment history.");
            }

            var fallbackEvents = new List<ShipmentHistoryEventDto>();
            if (shipment.loading_approved_at.HasValue)
            {
                string? approverName = null;
                string? approverRole = null;
                if (shipment.loading_approved_by.HasValue)
                {
                    var approver = await _userRepository.GetByIdAsync(shipment.loading_approved_by.Value, asNoTracking: true);
                    approverName = approver?.name;
                    approverRole = approver?.role.ToString();
                }

                fallbackEvents.Add(new ShipmentHistoryEventDto
                {
                    event_type = "LoadingApproved",
                    timestamp = shipment.loading_approved_at.Value,
                    details = "Pre-loading 3 documents approved; cargo cleared for vessel loading.",
                    actor_name = approverName,
                    actor_role = approverRole,
                    tx_id = null
                });
            }
            foreach (var doc in shipment.Documents.OrderBy(d => d.uploaded_at))
            {
                fallbackEvents.Add(new ShipmentHistoryEventDto
                {
                    event_type = doc.is_replaced ? "DocumentReplaced" : "DocumentUploaded",
                    timestamp = doc.uploaded_at,
                    details = $"{FormatDocTypeName(doc.document_type)}: {doc.file_name}",
                    actor_name = doc.UploadedByUser?.name,
                    actor_role = doc.UploadedByUser?.role.ToString(),
                    tx_id = doc.ledger_tx_id
                });

                if (doc.attested_at.HasValue)
                {
                    fallbackEvents.Add(new ShipmentHistoryEventDto
                    {
                        event_type = doc.attest_status switch
                        {
                            AttestStatus.Attested => "DocumentApproved",
                            AttestStatus.Rejected => "DocumentRejected",
                            AttestStatus.Superseded => "DocumentSuperseded",
                            _ => $"Document{doc.attest_status}"
                        },
                        timestamp = doc.attested_at.Value,
                        details = $"{FormatDocTypeName(doc.document_type)}: {FormatAttestStatusName(doc.attest_status)}",
                        actor_name = doc.AttestedByUser?.name,
                        actor_role = doc.AttestedByUser?.role.ToString(),
                        tx_id = doc.attest_tx_id
                    });
                }

                foreach (var ver in doc.DocumentVerifications.OrderBy(v => v.verified_at))
                {
                    fallbackEvents.Add(new ShipmentHistoryEventDto
                    {
                        event_type = "DocumentVerified",
                        timestamp = ver.verified_at,
                        details = $"{FormatDocTypeName(doc.document_type)} verified: {FormatVerificationStatusName(ver.status)}",
                        actor_name = ver.VerifiedByUser?.name,
                        actor_role = ver.VerifiedByUser?.role.ToString(),
                        tx_id = null
                    });
                }
            }

            fallbackEvents = fallbackEvents.OrderBy(e => e.timestamp).ToList();

            var ledgerHistory = await _ledgerService.GetShipmentHistoryAsync(id);
            if (ledgerHistory.IsSuccess && !string.IsNullOrWhiteSpace(ledgerHistory.RawJson))
            {
                try
                {
                    using var parsed = JsonDocument.Parse(ledgerHistory.RawJson);
                    return ServiceResult<ShipmentHistoryDto>.Success(new ShipmentHistoryDto
                    {
                        shipment_id = shipment.id,
                        shipment_number = shipment.shipment_number,
                        source = "Ledger",
                        ledger_available = true,
                        ledger_history = parsed.RootElement.Clone(),
                        fallback_events = fallbackEvents
                    });
                }
                catch (JsonException)
                {
                    // Fall back to SQL history on invalid JSON
                }
            }

            return ServiceResult<ShipmentHistoryDto>.Success(new ShipmentHistoryDto
            {
                shipment_id = shipment.id,
                shipment_number = shipment.shipment_number,
                source = "DatabaseFallback",
                ledger_available = false,
                ledger_history = null,
                fallback_events = fallbackEvents
            });
        }
        private static string FormatDocTypeName(DocumentType t) => t switch
        {
            DocumentType.LC => "Letter of Credit",
            DocumentType.CommercialInvoice => "Commercial Invoice",
            DocumentType.PackingList => "Packing List",
            DocumentType.BillOfLading => "Bill of Lading",
            DocumentType.CertificateOfOrigin => "Certificate of Origin",
            _ => t.ToString()
        };

        private static string FormatAttestStatusName(AttestStatus s) => s switch
        {
            AttestStatus.Attested => "Approved",
            AttestStatus.Rejected => "Rejected",
            AttestStatus.Superseded => "Superseded",
            _ => "Pending"
        };

        private static string FormatVerificationStatusName(VerificationStatus s) => s switch
        {
            VerificationStatus.VerifiedOnLedger => "Verified on Ledger",
            VerificationStatus.LedgerUnavailable_CacheOnly => "Verified (Local Record)",
            VerificationStatus.IntegrityMismatch => "Integrity Mismatch",
            VerificationStatus.NotAttested => "Not Approved",
            VerificationStatus.Superseded => "Superseded",
            _ => s.ToString()
        };
    }
}
