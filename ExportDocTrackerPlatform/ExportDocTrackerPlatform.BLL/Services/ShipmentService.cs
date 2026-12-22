using AutoMapper;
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
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IBuyerAccessService _buyerAccessService;
        private readonly ILedgerService _ledgerService;
        private readonly ILedgerOutboxService _outboxService;

        public ShipmentService(
            IShipmentRepository shipmentRepository,
            IExportOrderRepository exportOrderRepository,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IBuyerAccessService buyerAccessService,
            ILedgerService ledgerService,
            ILedgerOutboxService outboxService)
        {
            _shipmentRepository = shipmentRepository;
            _exportOrderRepository = exportOrderRepository;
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

            var shipment = _mapper.Map<Shipment>(dto);
            shipment.id = Guid.NewGuid();
            shipment.shipment_number = normalizedShipmentNo;
            shipment.bl_number = normalizedBl;
            shipment.vessel = string.IsNullOrWhiteSpace(dto.vessel) ? null : dto.vessel.Trim();
            shipment.port_of_loading = string.IsNullOrWhiteSpace(dto.port_of_loading) ? null : dto.port_of_loading.Trim();
            shipment.port_of_discharge = string.IsNullOrWhiteSpace(dto.port_of_discharge) ? null : dto.port_of_discharge.Trim();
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

        public async Task<ServiceResult<List<ShipmentDto>>> GetAllAsync()
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<List<ShipmentDto>>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? buyerFilter = null;
            if (currentUser.role == UserRole.Buyer)
            {
                var linkedBuyerId = await _buyerAccessService.GetLinkedBuyerIdAsync();
                if (!linkedBuyerId.HasValue)
                {
                    return ServiceResult<List<ShipmentDto>>.Success(new List<ShipmentDto>());
                }

                buyerFilter = linkedBuyerId.Value;
            }

            var shipments = await _shipmentRepository.GetShipmentsWithOrderAndChecklistAsync(buyerFilter);
            return ServiceResult<List<ShipmentDto>>.Success(_mapper.Map<List<ShipmentDto>>(shipments));
        }

        public async Task<ServiceResult<ShipmentDto>> GetByIdAsync(Guid id)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, asNoTracking: true);
            if (shipment == null)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (!await _buyerAccessService.CanCurrentUserAccessBuyerAsync(shipment.ExportOrder!.buyer_id))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only view your own shipments.");
            }

            return ServiceResult<ShipmentDto>.Success(_mapper.Map<ShipmentDto>(shipment));
        }

        public async Task<ServiceResult<ShipmentDto>> UpdateAsync(Guid id, UpdateShipmentDto dto)
        {
            if (dto.status.HasValue)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.BadRequest, "Shipment status cannot be updated via PUT; use /dispatch or /deliver endpoints.");
            }

            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (shipment.status != ShipmentStatus.Created)
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "Cannot update shipment details after dispatch.");
            }

            var normalizedBl = string.IsNullOrWhiteSpace(dto.bl_number) ? null : dto.bl_number.Trim();
            if (normalizedBl != null && await _shipmentRepository.ExistsByBlNumberAsync(normalizedBl, excludeShipmentId: id))
            {
                return ServiceResult<ShipmentDto>.Fail(ServiceStatusCodes.Conflict, "A shipment with this BL number already exists.");
            }

            shipment.bl_number = normalizedBl;
            shipment.vessel = string.IsNullOrWhiteSpace(dto.vessel) ? null : dto.vessel.Trim();
            shipment.port_of_loading = string.IsNullOrWhiteSpace(dto.port_of_loading) ? null : dto.port_of_loading.Trim();
            shipment.port_of_discharge = string.IsNullOrWhiteSpace(dto.port_of_discharge) ? null : dto.port_of_discharge.Trim();
            if (dto.etd.HasValue)
            {
                shipment.etd = dto.etd.Value;
            }

            await _shipmentRepository.SaveChangesAsync();

            return ServiceResult<ShipmentDto>.Success(_mapper.Map<ShipmentDto>(shipment), ServiceStatusCodes.Ok, "Shipment updated successfully.");
        }

        public async Task<ServiceResult<DispatchResultDto>> DispatchAsync(Guid id)
        {
            var shipment = await _shipmentRepository.GetByIdWithDetailsAsync(id, includeActiveDocs: true, asNoTracking: false);
            if (shipment == null)
            {
                return ServiceResult<DispatchResultDto>.Fail(ServiceStatusCodes.NotFound, "Shipment not found.");
            }

            if (shipment.status != ShipmentStatus.Created)
            {
                return ServiceResult<DispatchResultDto>.Fail(ServiceStatusCodes.BadRequest, "Shipment has already been dispatched.");
            }

            var missing = new List<MissingDocumentDto>();
            foreach (var docType in Enum.GetValues<DocumentType>())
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

            if (missing.Count > 0)
            {
                var blocked = new DispatchResultDto
                {
                    shipment_id = shipment.id,
                    shipment_number = shipment.shipment_number,
                    dispatched = false,
                    shipment_status = shipment.status,
                    order_status = shipment.ExportOrder!.status,
                    message = $"Dispatch blocked: {missing.Count} required document(s) are not yet attested.",
                    missing_documents = missing
                };

                return new ServiceResult<DispatchResultDto>
                {
                    StatusCode = ServiceStatusCodes.BadRequest,
                    Data = blocked,
                    Message = blocked.message
                };
            }

            shipment.status = ShipmentStatus.Dispatched;
            shipment.ExportOrder!.status = OrderStatus.Shipped;
            await _shipmentRepository.SaveChangesAsync();

            var ledgerResult = await _ledgerService.UpdateShipmentStatusAsync(shipment.id, ShipmentStatus.Dispatched);
            if (!ledgerResult.IsSuccess)
            {
                await _outboxService.EnqueueShipmentStatusAsync(shipment.id, ShipmentStatus.Dispatched);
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

            await _shipmentRepository.SaveChangesAsync();

            var deliverLedger = await _ledgerService.UpdateShipmentStatusAsync(shipment.id, ShipmentStatus.Delivered);
            if (!deliverLedger.IsSuccess)
            {
                await _outboxService.EnqueueShipmentStatusAsync(shipment.id, ShipmentStatus.Delivered);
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

            if (!await _buyerAccessService.CanCurrentUserAccessBuyerAsync(shipment.ExportOrder!.buyer_id))
            {
                return ServiceResult<ShipmentHistoryDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only view history for your own shipments.");
            }

            var fallbackEvents = new List<ShipmentHistoryEventDto>();
            foreach (var doc in shipment.Documents.OrderBy(d => d.uploaded_at))
            {
                fallbackEvents.Add(new ShipmentHistoryEventDto
                {
                    event_type = doc.is_replaced ? "DocumentUploaded (Replaced)" : "DocumentUploaded",
                    timestamp = doc.uploaded_at,
                    details = $"{doc.document_type}: {doc.file_name} (sha256: {doc.file_hash})",
                    tx_id = doc.ledger_tx_id
                });

                if (doc.attested_at.HasValue)
                {
                    fallbackEvents.Add(new ShipmentHistoryEventDto
                    {
                        event_type = $"Document{doc.attest_status}",
                        timestamp = doc.attested_at.Value,
                        details = $"{doc.document_type}: {doc.attest_status}",
                        tx_id = doc.attest_tx_id
                    });
                }

                foreach (var ver in doc.DocumentVerifications.OrderBy(v => v.verified_at))
                {
                    fallbackEvents.Add(new ShipmentHistoryEventDto
                    {
                        event_type = $"DocumentVerified ({ver.status})",
                        timestamp = ver.verified_at,
                        details = $"{doc.document_type} verified with status {ver.status}",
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
    }
}
