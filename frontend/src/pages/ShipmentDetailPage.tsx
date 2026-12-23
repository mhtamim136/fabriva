import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowLeft,
  CheckCircle2,
  History,
  Pencil,
  Send,
  Truck,
} from 'lucide-react';
import { ApiError } from '../api/client';
import { documentsApi, shipmentsApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { DocumentSlotCard } from '../components/DocumentSlotCard';
import { RouteTrack } from '../components/RouteTrack';
import { useToast } from '../components/ToastProvider';
import {
  Button,
  Card,
  FieldLabel,
  HashChip,
  Input,
  Modal,
  StatusBadge,
} from '../components/ui';
import { validatePdfFile } from '../lib/pdf';
import {
  canAttestDocType,
  formatDate,
  formatDateTime,
  requiredAttesterFor,
  toDateInputValue,
} from '../lib/utils';
import {
  DOCUMENT_LABELS,
  DOCUMENT_TYPES,
  type ApproveLoadingResultDto,
  type AttestStatus,
  type DispatchResultDto,
  type DocumentType,
  type MissingDocumentDto,
} from '../types/api';

export function ShipmentDetailPage() {
  const { id = '' } = useParams();
  const { user } = useAuth();
  const { notify } = useToast();
  const queryClient = useQueryClient();

  const [editOpen, setEditOpen] = useState(false);
  const [blNumber, setBlNumber] = useState('');
  const [vessel, setVessel] = useState('');
  const [pol, setPol] = useState('');
  const [pod, setPod] = useState('');
  const [etd, setEtd] = useState('');

  const [blockedList, setBlockedList] = useState<MissingDocumentDto[] | null>(null);
  const [uploadingType, setUploadingType] = useState<DocumentType | null>(null);
  const [selectedFiles, setSelectedFiles] = useState<Partial<Record<DocumentType, File>>>({});

  const [rejectDocId, setRejectDocId] = useState<string | null>(null);
  const [rejectDocRowVersion, setRejectDocRowVersion] = useState('');
  const [rejectReason, setRejectReason] = useState('');
  const [waiveDocId, setWaiveDocId] = useState<string | null>(null);
  const [waiveDocRowVersion, setWaiveDocRowVersion] = useState('');
  const [waiveNote, setWaiveNote] = useState('');
  const [lcOpen, setLcOpen] = useState(false);
  const [lcNumber, setLcNumber] = useState('');
  const [lcAmount, setLcAmount] = useState('');
  const [lcCurrency, setLcCurrency] = useState('USD');
  const [lcExpiry, setLcExpiry] = useState('');
  const [lcPartialAllowed, setLcPartialAllowed] = useState(false);
  const [lcFile, setLcFile] = useState<File | null>(null);

  const shipmentQuery = useQuery({
    queryKey: ['shipment', id],
    queryFn: () => shipmentsApi.getById(id),
    enabled: Boolean(id),
  });

  const docsQuery = useQuery({
    queryKey: ['shipment-docs', id],
    queryFn: () => documentsApi.getByShipment(id),
    enabled: Boolean(id),
  });

  const historyQuery = useQuery({
    queryKey: ['shipment-history', id],
    queryFn: () => shipmentsApi.getHistory(id),
    enabled: Boolean(id),
  });

  const invalidateShipmentData = async () => {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['shipment', id] }),
      queryClient.invalidateQueries({ queryKey: ['shipment-docs', id] }),
      queryClient.invalidateQueries({ queryKey: ['shipment-history', id] }),
      queryClient.invalidateQueries({ queryKey: ['shipments'] }),
      queryClient.invalidateQueries({ queryKey: ['orders'] }),
    ]);
  };

  const updateMetaMutation = useMutation({
    mutationFn: () =>
      shipmentsApi.update(id, {
        bl_number: blNumber.trim() || null,
        vessel: vessel.trim() || null,
        port_of_loading: pol.trim() || null,
        port_of_discharge: pod.trim() || null,
        etd: etd || null,
        row_version: shipmentQuery.data?.row_version ?? '',
      }),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      await invalidateShipmentData();
      setEditOpen(false);
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to update shipment.', 'error');
    },
  });

  const approveLoadingMutation = useMutation({
    mutationFn: () => shipmentsApi.approveLoading(id),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      await invalidateShipmentData();
    },
    onError: (err) => {
      if (err instanceof ApiError && err.status === 400) {
        const body = err.data as ApproveLoadingResultDto | null;
        if (body?.missing_documents?.length) {
          setBlockedList(body.missing_documents);
          notify(body.message, 'error');
          return;
        }
      }
      notify(err instanceof ApiError ? err.message : 'Loading approval failed.', 'error');
    },
  });

  const dispatchMutation = useMutation({
    mutationFn: () => shipmentsApi.dispatch(id),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      await invalidateShipmentData();
    },
    onError: (err) => {
      if (err instanceof ApiError && err.status === 400) {
        const body = err.data as DispatchResultDto | null;
        if (body?.missing_documents?.length) {
          setBlockedList(body.missing_documents);
          notify(body.message, 'error');
          return;
        }
      }
      notify(err instanceof ApiError ? err.message : 'Dispatch failed.', 'error');
    },
  });

  const deliverMutation = useMutation({
    mutationFn: () => shipmentsApi.deliver(id),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      await invalidateShipmentData();
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to confirm delivery.', 'error');
    },
  });

  const attestMutation = useMutation({
    mutationFn: ({
      docId,
      decision,
      rowVersion,
      reason,
    }: {
      docId: string;
      decision: Exclude<AttestStatus, 'Pending' | 'Superseded'>;
      rowVersion: string;
      reason?: string;
    }) => documentsApi.attest(docId, decision, rowVersion, reason),
    onSuccess: async (res) => {
      notify(res.message, res.document.attest_status === 'Rejected' ? 'info' : 'success');
      setRejectDocId(null);
      setRejectReason('');
      await invalidateShipmentData();
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Approval action failed.', 'error');
    },
  });

  const waiveMutation = useMutation({
    mutationFn: ({ docId, note, rowVersion }: { docId: string; note: string; rowVersion: string }) =>
      documentsApi.waive(docId, note, rowVersion),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      setWaiveDocId(null);
      setWaiveNote('');
      await invalidateShipmentData();
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Waiver failed.', 'error');
    },
  });

  const anchorLcMutation = useMutation({
    mutationFn: () => {
      if (!lcFile) throw new Error('Select an LC PDF file.');
      return documentsApi.anchorLc(id, {
        lc_number: lcNumber.trim(),
        lc_amount: Number(lcAmount),
        lc_currency: lcCurrency.trim() || 'USD',
        lc_expiry_date: lcExpiry,
        partial_shipment_allowed: lcPartialAllowed,
        file: lcFile,
      });
    },
    onSuccess: async (res) => {
      notify(res.message, 'success');
      setLcOpen(false);
      setLcFile(null);
      await invalidateShipmentData();
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to anchor LC.', 'error');
    },
  });

  const retryLedgerMutation = useMutation({
    mutationFn: (docId: string) => documentsApi.retryLedger(docId),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      await invalidateShipmentData();
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Sync retry failed.', 'error');
    },
  });

  const handleUpload = async (docType: DocumentType) => {
    const file = selectedFiles[docType];
    if (!file) {
      notify('Select a PDF file first.', 'error');
      return;
    }

    const validationError = await validatePdfFile(file);
    if (validationError) {
      notify(validationError, 'error');
      return;
    }

    setUploadingType(docType);
    try {
      const res = await documentsApi.upload(id, docType, file);
      notify(res.message, res.document.ledger_status === 'Registered' ? 'success' : 'info');
      setSelectedFiles((prev) => ({ ...prev, [docType]: undefined }));
      await invalidateShipmentData();
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Upload failed.', 'error');
    } finally {
      setUploadingType(null);
    }
  };

  if (shipmentQuery.isLoading) {
    return <Card className="p-6 text-sm text-slate-500">Loading shipment details...</Card>;
  }

  if (shipmentQuery.isError || !shipmentQuery.data) {
    const msg =
      shipmentQuery.error instanceof ApiError
        ? shipmentQuery.error.message
        : 'Unable to load shipment.';
    return (
      <Card className="p-6">
        <div className="text-sm text-red-600 mb-3">{msg}</div>
        <Link to="/shipments">
          <Button variant="outline" size="sm">
            <ArrowLeft className="h-3.5 w-3.5" />
            Back to Shipments
          </Button>
        </Link>
      </Card>
    );
  }

  const shipment = shipmentQuery.data;
  const docs = docsQuery.data ?? [];
  const history = historyQuery.data;
  const replacedDocs = docs.filter((d) => d.is_replaced);
  const attestedCount = shipment.checklist.filter((c) => c.status === 'Attested').length;
  const allAttested = attestedCount === 5;
  const preLoadingAttestedCount = shipment.checklist.filter(
    (c) =>
      (c.document_type === 'LC' || c.document_type === 'CommercialInvoice' || c.document_type === 'PackingList') &&
      c.status === 'Attested',
  ).length;
  const preLoadingReady = preLoadingAttestedCount === 3;
  const isCreated = shipment.status === 'Created';
  const isLoadingApproved = shipment.status === 'LoadingApproved';
  const isEditable = isCreated || isLoadingApproved;

  const stages = [
    { label: 'Created', done: true },
    { label: `Pre-Load (${preLoadingAttestedCount}/3)`, done: preLoadingReady || !isCreated },
    { label: 'Loading Cleared', done: !isCreated },
    { label: 'B/L, COO & Dispatched', done: shipment.status === 'Dispatched' || shipment.status === 'Delivered' },
    { label: 'Delivered', done: shipment.status === 'Delivered' },
  ];

  const openEditModal = () => {
    setBlNumber(shipment.bl_number ?? '');
    setVessel(shipment.vessel ?? '');
    setPol(shipment.port_of_loading ?? '');
    setPod(shipment.port_of_discharge ?? '');
    setEtd(toDateInputValue(shipment.etd));
    setEditOpen(true);
  };

  const handleMetaSubmit = (e: FormEvent) => {
    e.preventDefault();
    updateMetaMutation.mutate();
  };

  return (
    <div className="space-y-6">
      <div>
        <Link
          to="/shipments"
          className="inline-flex items-center gap-1.5 text-xs font-medium text-slate-500 hover:text-slate-900 mb-3"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Back to Shipments
        </Link>

        <Card className="p-5 sm:p-6 space-y-5">
          <div className="flex flex-wrap items-start justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-2.5">
                <h1 className="font-mono text-xl font-bold text-slate-900">
                  {shipment.shipment_number}
                </h1>
                <StatusBadge value={shipment.status} />
                <span className="text-xs text-slate-500">
                  Order <span className="font-mono font-medium text-slate-700">{shipment.order_number}</span>
                </span>
              </div>
              <div className="mt-1.5 flex flex-wrap gap-x-5 gap-y-1 text-xs text-slate-500">
                {shipment.buyer_name && (
                  <span>
                    Buyer: <strong className="text-slate-800">{shipment.buyer_name}{shipment.buyer_country ? ` (${shipment.buyer_country})` : ''}</strong>
                  </span>
                )}
                {shipment.product_description && (
                  <span>Goods: <strong className="text-slate-800">{shipment.product_description}</strong></span>
                )}
                <span>BL Number: <strong className="font-mono text-slate-800">{shipment.bl_number || '—'}</strong></span>
                <span>Estimated Departure: <strong className="text-slate-800">{formatDate(shipment.etd)}</strong></span>
                {shipment.advising_bank_name && (
                  <span>Advising Bank: <strong className="text-slate-800">{shipment.advising_bank_name}</strong></span>
                )}
              </div>
            </div>

            <div className="flex flex-wrap items-center gap-2 w-full sm:w-auto">
              {isEditable && (user?.role === 'Exporter' || user?.role === 'Admin') && (
                <Button size="sm" variant="outline" onClick={openEditModal}>
                  <Pencil className="h-3.5 w-3.5" />
                  Edit Details
                </Button>
              )}

              {isCreated && user?.role === 'Admin' && (
                <Button
                  size="sm"
                  variant={preLoadingReady ? 'success' : 'outline'}
                  disabled={!preLoadingReady || approveLoadingMutation.isPending}
                  title={
                    preLoadingReady
                      ? 'All 3 pre-loading documents are approved — click to approve loading'
                      : `Locked until LC, Commercial Invoice, and Packing List are approved (${preLoadingAttestedCount}/3)`
                  }
                  onClick={() => approveLoadingMutation.mutate()}
                >
                  <CheckCircle2 className="h-3.5 w-3.5" />
                  {approveLoadingMutation.isPending
                    ? 'Approving...'
                    : preLoadingReady
                      ? 'Approve Loading (3/3)'
                      : `Loading Locked (${preLoadingAttestedCount}/3)`}
                </Button>
              )}

              {isEditable && user?.role === 'Exporter' && (
                <Button
                  size="sm"
                  variant={isLoadingApproved && allAttested ? 'success' : 'outline'}
                  disabled={!(isLoadingApproved && allAttested) || dispatchMutation.isPending}
                  title={
                    isLoadingApproved && allAttested
                      ? 'All 5 documents approved and loading cleared — ready to dispatch'
                      : !isLoadingApproved
                        ? 'Requires Admin loading approval (3/3 pre-load docs) first'
                        : `Requires all 5 documents approved (${attestedCount}/5)`
                  }
                  onClick={() => dispatchMutation.mutate()}
                >
                  <Send className="h-3.5 w-3.5" />
                  {dispatchMutation.isPending
                    ? 'Dispatching...'
                    : isLoadingApproved && allAttested
                      ? 'Final Dispatch'
                      : !isLoadingApproved
                        ? `Dispatch Locked (Pre-Load ${preLoadingAttestedCount}/3)`
                        : `Dispatch Locked (${attestedCount}/5)`}
                </Button>
              )}

              {shipment.status === 'Dispatched' && user?.role === 'Buyer' && (
                <Button
                  size="sm"
                  variant="success"
                  disabled={deliverMutation.isPending}
                  onClick={() => deliverMutation.mutate()}
                >
                  <Truck className="h-3.5 w-3.5" />
                  {deliverMutation.isPending ? 'Confirming...' : 'Confirm Delivery'}
                </Button>
              )}
            </div>
          </div>

          <div className="grid grid-cols-2 sm:grid-cols-5 gap-2">
            {stages.map((st, idx) => (
              <div
                key={st.label}
                className={`flex items-center gap-2 rounded-lg border px-3 py-2 text-xs font-medium ${
                  st.done
                    ? 'border-emerald-200 bg-emerald-50/80 text-emerald-800'
                    : 'border-slate-200 bg-slate-50 text-slate-500'
                }`}
              >
                <span
                  className={`flex h-5 w-5 items-center justify-center rounded-full text-[11px] font-bold shrink-0 ${
                    st.done ? 'bg-emerald-600 text-white' : 'bg-slate-200 text-slate-600'
                  }`}
                >
                  {idx + 1}
                </span>
                <span className="truncate">{st.label}</span>
              </div>
            ))}
          </div>

          <RouteTrack
            origin={shipment.port_of_loading}
            destination={shipment.port_of_discharge}
            vessel={shipment.vessel}
            status={shipment.status}
          />

          <div
            className={`flex flex-wrap items-center justify-between gap-3 rounded-xl border px-4 py-3 text-sm ${
              shipment.status === 'Delivered' || allAttested
                ? 'border-emerald-200 bg-emerald-50/70 text-emerald-900'
                : 'border-amber-200 bg-amber-50/70 text-amber-900'
            }`}
          >
            <div className="flex items-center gap-2">
              {allAttested ? (
                <CheckCircle2 className="h-4 w-4 text-emerald-600 shrink-0" />
              ) : (
                <AlertTriangle className="h-4 w-4 text-amber-600 shrink-0" />
              )}
              <span className="font-medium">
                {shipment.status === 'Dispatched'
                  ? 'Shipment dispatched — all 5 compliance documents & B/L verified.'
                  : shipment.status === 'Delivered'
                    ? 'Cargo delivered and archived.'
                    : isLoadingApproved && allAttested
                      ? 'B/L Approved (5/5) — Exporter may trigger Final Dispatch.'
                      : isLoadingApproved
                        ? 'Loading Cleared (3/3 Pre-Load Approved) — upload & attest B/L and COO for final dispatch.'
                        : preLoadingReady
                          ? 'Pre-Load Docs Complete (3/3) — click Approve Loading to clear cargo for vessel loading.'
                          : `Pre-Load Locked (${preLoadingAttestedCount}/3 Pre-Load Docs) — anchor LC and attest Invoice & Packing List first.`}
              </span>
            </div>
            <span className="font-mono text-xs font-semibold tabular-nums">{attestedCount} / 5</span>
          </div>
        </Card>
      </div>

      <div>
        <h2 className="text-sm font-semibold text-slate-900 mb-3">
          5 Required Export Documents
        </h2>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {DOCUMENT_TYPES.map((docType) => {
            const checklist = shipment.checklist.find((c) => c.document_type === docType);
            const activeDoc = docs.find((d) => d.document_type === docType && !d.is_replaced);
            const canVerify =
              Boolean(activeDoc) &&
              (user?.role === 'Buyer' || user?.role === 'Bank' || user?.role === 'Exporter' || user?.role === 'Admin');
            const canRetryLedger =
              Boolean(activeDoc) &&
              (user?.role === 'Exporter' || user?.role === 'Admin') &&
              (activeDoc!.ledger_status !== 'Registered' ||
                (activeDoc!.attest_status === 'Attested' && !activeDoc!.attest_tx_id));

            return (
              <DocumentSlotCard
                key={docType}
                shipmentId={shipment.id}
                docType={docType}
                checklistStatus={checklist?.status ?? 'Pending'}
                activeDoc={activeDoc}
                requiredSealBy={requiredAttesterFor(docType)}
                canUpload={isEditable && user?.role === 'Exporter' && docType !== 'LC'}
                canAnchorLc={Boolean(isEditable && user?.role === 'Bank' && docType === 'LC')}
                canWaive={Boolean(isEditable && user?.role === 'Buyer' && activeDoc)}
                canAttest={Boolean(isEditable && activeDoc && docType !== 'LC' && canAttestDocType(user?.role, docType))}
                canVerify={canVerify}
                canRetryLedger={canRetryLedger}
                selectedFile={selectedFiles[docType]}
                uploading={uploadingType === docType}
                busyAction={attestMutation.isPending || retryLedgerMutation.isPending || waiveMutation.isPending || anchorLcMutation.isPending}
                onSelectFile={(f) => setSelectedFiles((prev) => ({ ...prev, [docType]: f }))}
                onUpload={() => void handleUpload(docType)}
                onAttest={() =>
                  activeDoc &&
                  attestMutation.mutate({
                    docId: activeDoc.id,
                    decision: 'Attested',
                    rowVersion: activeDoc.row_version,
                  })
                }
                onReject={() => {
                  if (activeDoc) {
                    setRejectDocId(activeDoc.id);
                    setRejectDocRowVersion(activeDoc.row_version);
                    setRejectReason('');
                  }
                }}
                onAnchorLc={() => {
                  setLcNumber('');
                  setLcAmount('');
                  setLcCurrency('');
                  setLcExpiry('');
                  setLcPartialAllowed(false);
                  setLcFile(null);
                  setLcOpen(true);
                }}
                onWaive={() => {
                  if (activeDoc) {
                    setWaiveDocId(activeDoc.id);
                    setWaiveDocRowVersion(activeDoc.row_version);
                    setWaiveNote('');
                  }
                }}
                onRetryLedger={() => activeDoc && retryLedgerMutation.mutate(activeDoc.id)}
              />
            );
          })}
        </div>
      </div>

      {replacedDocs.length > 0 && (
        <Card>
          <div className="border-b border-slate-200 px-5 py-3.5 text-sm font-semibold text-slate-900">
            Replaced Document Versions ({replacedDocs.length})
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-xs text-left">
              <thead className="bg-slate-50 text-slate-500 border-b border-slate-200">
                <tr>
                  <th className="px-4 py-2.5">Type</th>
                  <th className="px-4 py-2.5">File</th>
                  <th className="px-4 py-2.5">File Fingerprint</th>
                  <th className="px-4 py-2.5">Record Tx</th>
                  <th className="px-4 py-2.5">Uploaded At</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {replacedDocs.map((d) => (
                  <tr key={d.id}>
                    <td className="px-4 py-2.5 font-medium">{DOCUMENT_LABELS[d.document_type]}</td>
                    <td className="px-4 py-2.5 text-slate-600">{d.file_name}</td>
                    <td className="px-4 py-2.5"><HashChip value={d.file_hash} /></td>
                    <td className="px-4 py-2.5"><HashChip value={d.ledger_tx_id} /></td>
                    <td className="px-4 py-2.5 text-slate-500">{formatDateTime(d.uploaded_at)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      )}

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 px-5 py-4">
          <div className="flex items-center gap-2">
            <History className="h-4 w-4 text-[#2563EB]" />
            <h2 className="text-sm font-semibold text-slate-900">Audit &amp; Verification History</h2>
          </div>
          {history && (
            <StatusBadge
              value={history.source}
              label={history.source === 'Ledger' ? 'Ledger Synced' : 'Local Record'}
            />
          )}
        </div>

        <div className="p-5 space-y-6">
          {history?.ledger_history && history.ledger_history.length > 0 && (
            <div>
              <div className="text-xs font-semibold uppercase tracking-wide text-slate-500 mb-3">
                Verified Checkpoints
              </div>
              <div className="relative pl-5 space-y-3 before:absolute before:left-1.5 before:top-2 before:bottom-2 before:w-0.5 before:bg-indigo-200">
                {history.ledger_history.map((entry) => (
                  <div
                    key={entry.txId}
                    className="relative flex flex-wrap items-center justify-between gap-2 rounded-lg border border-indigo-100 bg-indigo-50/50 px-3.5 py-2.5 text-xs"
                  >
                    <span className="absolute -left-5 top-3.5 h-3 w-3 rounded-full border-2 border-white bg-[#2563EB]" />
                    <div className="flex items-center gap-2.5">
                      <StatusBadge value={entry.value?.status ?? 'Ledger'} />
                      <span className="font-mono text-slate-700">{formatDateTime(entry.timestamp)}</span>
                    </div>
                    <HashChip value={entry.txId} label="Tx" />
                  </div>
                ))}
              </div>
            </div>
          )}

          <div>
            <div className="text-xs font-semibold uppercase tracking-wide text-slate-500 mb-3">
              Activity Log
            </div>
            {!history || history.fallback_events.length === 0 ? (
              <div className="text-xs text-slate-400">No events recorded yet.</div>
            ) : (
              <div className="relative pl-5 space-y-3 before:absolute before:left-1.5 before:top-2 before:bottom-2 before:w-0.5 before:bg-slate-200">
                {history.fallback_events.map((ev, idx) => {
                  const eventLabel: Record<string, string> = {
                    LoadingApproved: 'Loading Approved',
                    DocumentUploaded: 'Document Uploaded',
                    DocumentReplaced: 'Document Replaced',
                    DocumentApproved: 'Document Approved',
                    DocumentRejected: 'Document Rejected',
                    DocumentSuperseded: 'Document Superseded',
                    DocumentVerified: 'Document Verified',
                  };
                  return (
                  <div
                    key={`${ev.timestamp}-${idx}`}
                    className="relative flex flex-wrap items-center justify-between gap-2 rounded-lg border border-slate-200 bg-white px-3.5 py-2.5 text-xs"
                  >
                    <span className="absolute -left-5 top-3.5 h-3 w-3 rounded-full border-2 border-white bg-emerald-500" />
                    <div className="min-w-0">
                      <div className="font-semibold text-slate-900">
                        {eventLabel[ev.event_type] ?? ev.event_type}
                        {ev.actor_name && (
                          <span className="ml-2 font-normal text-slate-500">
                            by <strong className="text-slate-700">{ev.actor_name}</strong>
                            {ev.actor_role ? ` (${ev.actor_role})` : ''}
                          </span>
                        )}
                      </div>
                      <div className="text-slate-500 mt-0.5 break-words">{ev.details}</div>
                    </div>
                    <div className="flex items-center gap-2 shrink-0">
                      {ev.tx_id && <HashChip value={ev.tx_id} label="Tx" />}
                      <span className="text-slate-400">{formatDateTime(ev.timestamp)}</span>
                    </div>
                  </div>
                  );
                })}
              </div>
            )}
          </div>
        </div>
      </Card>

      <Modal open={editOpen} title="Edit Shipment Details" onClose={() => setEditOpen(false)}>
        <form onSubmit={handleMetaSubmit} className="space-y-3.5">
          <div>
            <FieldLabel label="BL Number" />
            <Input value={blNumber} onChange={(e) => setBlNumber(e.target.value)} className="font-mono" />
          </div>
          <div>
            <FieldLabel label="Vessel" />
            <Input value={vessel} onChange={(e) => setVessel(e.target.value)} />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <FieldLabel label="Port of Loading" />
              <Input value={pol} onChange={(e) => setPol(e.target.value)} />
            </div>
            <div>
              <FieldLabel label="Port of Discharge" />
              <Input value={pod} onChange={(e) => setPod(e.target.value)} />
            </div>
          </div>
          <div>
            <FieldLabel label="ETD" />
            <Input type="date" value={etd} onChange={(e) => setEtd(e.target.value)} />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setEditOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={updateMetaMutation.isPending}>
              {updateMetaMutation.isPending ? 'Saving...' : 'Save Changes'}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        open={Boolean(blockedList)}
        title="Dispatch Blocked — Incomplete Checklist"
        onClose={() => setBlockedList(null)}
      >
        <p className="text-sm text-slate-600 mb-4">
          All 5 required trade documents must be uploaded and approved before this shipment can be dispatched.
        </p>
        <div className="space-y-2 mb-5">
          {blockedList?.map((m) => (
            <div
              key={m.document_type}
              className="flex items-center justify-between rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-xs"
            >
              <span className="font-medium text-red-900">{DOCUMENT_LABELS[m.document_type]}</span>
              <div className="flex items-center gap-2">
                <StatusBadge value={m.checklist_status} />
                {m.attest_status && <StatusBadge value={m.attest_status} />}
              </div>
            </div>
          ))}
        </div>
        <div className="flex justify-end">
          <Button variant="secondary" onClick={() => setBlockedList(null)}>Close</Button>
        </div>
      </Modal>

      <Modal open={Boolean(rejectDocId)} title="Reject Document" onClose={() => setRejectDocId(null)}>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (rejectDocId && rejectReason.trim()) {
              attestMutation.mutate({
                docId: rejectDocId,
                decision: 'Rejected',
                rowVersion: rejectDocRowVersion,
                reason: rejectReason.trim(),
              });
            }
          }}
          className="space-y-3"
        >
          <FieldLabel label="Rejection Reason" required />
          <Input
            value={rejectReason}
            onChange={(e) => setRejectReason(e.target.value)}
            placeholder="Explain why this document is rejected..."
            required
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setRejectDocId(null)}>Cancel</Button>
            <Button type="submit" variant="danger" disabled={attestMutation.isPending || !rejectReason.trim()}>
              Confirm Reject
            </Button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(waiveDocId)} title="Waive Pre-Check Discrepancy" onClose={() => setWaiveDocId(null)}>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (waiveDocId && waiveNote.trim().length >= 5) {
              waiveMutation.mutate({
                docId: waiveDocId,
                note: waiveNote.trim(),
                rowVersion: waiveDocRowVersion,
              });
            }
          }}
          className="space-y-3"
        >
          <FieldLabel label="Buyer Waiver Note" required />
          <Input
            value={waiveNote}
            onChange={(e) => setWaiveNote(e.target.value)}
            placeholder="Accept discrepancy and authorize authority attestation..."
            required
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setWaiveDocId(null)}>Cancel</Button>
            <Button type="submit" variant="success" disabled={waiveMutation.isPending || waiveNote.trim().length < 5}>
              Submit Waiver
            </Button>
          </div>
        </form>
      </Modal>

      <Modal open={lcOpen} title="Bank — Anchor Structured LC" onClose={() => setLcOpen(false)}>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            anchorLcMutation.mutate();
          }}
          className="space-y-3"
        >
          <div>
            <FieldLabel label="LC Number" required />
            <Input value={lcNumber} onChange={(e) => setLcNumber(e.target.value)} placeholder="LC-2027-001" required />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div>
              <FieldLabel label="LC Amount" required />
              <Input type="number" step="0.01" value={lcAmount} onChange={(e) => setLcAmount(e.target.value)} required />
            </div>
            <div>
              <FieldLabel label="Currency" required />
              <Input value={lcCurrency} onChange={(e) => setLcCurrency(e.target.value)} placeholder="e.g. USD" required />
            </div>
          </div>
          <div>
            <FieldLabel label="Expiry Date" required />
            <Input type="date" value={lcExpiry} onChange={(e) => setLcExpiry(e.target.value)} required />
          </div>
          <label className="flex items-center gap-2 text-xs text-slate-700 cursor-pointer select-none">
            <input
              type="checkbox"
              checked={lcPartialAllowed}
              onChange={(e) => setLcPartialAllowed(e.target.checked)}
              className="h-4 w-4 rounded border-slate-300 text-[#2563EB]"
            />
            Allow Partial Shipments under this LC
          </label>
          <div>
            <FieldLabel label="LC PDF File" required />
            <input
              type="file"
              accept=".pdf,application/pdf"
              required
              onChange={(e) => setLcFile(e.target.files?.[0] ?? null)}
              className="w-full text-xs text-slate-700"
            />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setLcOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={anchorLcMutation.isPending || !lcFile}>
              {anchorLcMutation.isPending ? 'Anchoring...' : 'Anchor LC on Ledger'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
