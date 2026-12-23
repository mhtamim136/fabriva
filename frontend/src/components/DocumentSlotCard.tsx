import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Anchor,
  Award,
  Download,
  ExternalLink,
  Eye,
  FileCheck2,
  FileUp,
  Landmark,
  PackageCheck,
  ReceiptText,
  RefreshCw,
  ShieldCheck,
  Upload,
  XCircle,
} from 'lucide-react';
import { documentsApi } from '../api/endpoints';
import { formatDateTime, PRECHECK_LABELS } from '../lib/utils';
import type { ChecklistStatus, DocumentDto, DocumentType } from '../types/api';
import { DOCUMENT_LABELS } from '../types/api';
import { useToast } from './ToastProvider';
import { Button, Card, HashChip, Modal, StatusBadge } from './ui';

const DOC_ICONS: Record<DocumentType, typeof Landmark> = {
  LC: Landmark,
  CommercialInvoice: ReceiptText,
  PackingList: PackageCheck,
  BillOfLading: Anchor,
  CertificateOfOrigin: Award,
};

function accentClass(primaryState: string) {
  if (primaryState === 'Rejected') return 'border-l-4 border-l-red-500';
  if (primaryState === 'Attested') return 'border-l-4 border-l-emerald-500';
  if (primaryState === 'PendingReview') return 'border-l-4 border-l-amber-500';
  return 'border-l-4 border-l-slate-300';
}

export function DocumentSlotCard({
  shipmentId,
  docType,
  checklistStatus,
  activeDoc,
  requiredSealBy,
  canUpload,
  canAttest,
  canVerify,
  canRetryLedger,
  selectedFile,
  uploading,
  busyAction,
  onSelectFile,
  onUpload,
  onAttest,
  onReject,
  onAnchorLc,
  onWaive,
  onRetryLedger,
  canAnchorLc,
  canWaive,
}: {
  shipmentId: string;
  docType: DocumentType;
  checklistStatus: ChecklistStatus;
  activeDoc: DocumentDto | undefined;
  requiredSealBy: string;
  canUpload: boolean;
  canAttest: boolean;
  canVerify: boolean;
  canRetryLedger: boolean;
  canAnchorLc?: boolean;
  canWaive?: boolean;
  selectedFile: File | undefined;
  uploading: boolean;
  busyAction: boolean;
  onSelectFile: (file: File | undefined) => void;
  onUpload: () => void;
  onAttest: () => void;
  onReject: () => void;
  onAnchorLc?: () => void;
  onWaive?: () => void;
  onRetryLedger: () => void;
}) {
  const { notify } = useToast();
  const [viewingFile, setViewingFile] = useState(false);
  const [fileMissing, setFileMissing] = useState(false);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const Icon = DOC_ICONS[docType];

  useEffect(() => {
    return () => {
      if (previewUrl) URL.revokeObjectURL(previewUrl);
    };
  }, [previewUrl]);

  const closePreview = () => {
    if (previewUrl) URL.revokeObjectURL(previewUrl);
    setPreviewUrl(null);
  };

  // Single truthful primary state (avoids showing Uploaded + Rejected + Registered simultaneously).
  const isRejected = activeDoc?.attest_status === 'Rejected';
  const isApproved = activeDoc?.attest_status === 'Attested' || (!activeDoc && checklistStatus === 'Attested');
  const hasDiscrepancy = activeDoc?.precheck_status === 'Failed' && !activeDoc.waived_by_buyer;
  const primaryStatus = !activeDoc
    ? 'WaitingUpload'
    : isRejected
      ? 'Rejected'
      : isApproved
        ? 'Attested'
        : 'PendingReview';

  const approverLabel = requiredSealBy === 'Bank' ? 'Trade Bank' : 'Port Authority';

  const handleViewPdf = async () => {
    if (!activeDoc) return;
    setViewingFile(true);
    try {
      const res = await fetch(documentsApi.fileUrl(activeDoc.id), { credentials: 'include' });
      if (!res.ok) {
        let msg = 'Document file is unavailable on this server. Please re-upload it.';
        try {
          const data = await res.json();
          if (res.status === 404) {
            setFileMissing(true);
            msg = 'Stored PDF file is missing on this server. Please re-upload it to restore preview and verification.';
          } else if (data?.message) {
            msg = String(data.message);
          }
        } catch {
          if (res.status === 404) setFileMissing(true);
        }
        notify(msg, 'error');
        return;
      }

      const contentType = res.headers.get('content-type') ?? '';
      if (!contentType.includes('pdf')) {
        notify('The server did not return a valid PDF file.', 'error');
        return;
      }

      setFileMissing(false);
      const blob = await res.blob();
      if (previewUrl) URL.revokeObjectURL(previewUrl);
      setPreviewUrl(URL.createObjectURL(blob));
    } catch {
      notify('Unable to load PDF file right now. Please try again.', 'error');
    } finally {
      setViewingFile(false);
    }
  };

  return (
    <>
      <Card className={`p-4 flex flex-col justify-between gap-3.5 ${accentClass(primaryStatus)}`}>
        <div>
          <div className="flex items-start justify-between gap-2">
            <div className="flex items-start gap-2.5">
              <div className="rounded-lg bg-slate-100 p-2 text-[#0B2239] shrink-0">
                <Icon className="h-4 w-4" />
              </div>
              <div>
                <div className="text-sm font-semibold text-slate-900">{DOCUMENT_LABELS[docType]}</div>
                <div className="text-xs text-slate-500 mt-0.5">
                  Sign-off by: <span className="font-medium text-slate-700">{approverLabel}</span>
                </div>
              </div>
            </div>

            <StatusBadge value={primaryStatus} />
          </div>

          {activeDoc ? (
            <div className="mt-3 rounded-lg border border-slate-200 bg-slate-50/80 p-3 space-y-2 text-xs">
              <div className="flex items-center justify-between gap-2">
                <span className="font-medium text-slate-800 truncate" title={activeDoc.file_name}>
                  {activeDoc.file_name}
                </span>
                <span className="text-slate-400 shrink-0 text-[11px]">
                  {formatDateTime(activeDoc.uploaded_at)}
                </span>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <HashChip value={activeDoc.file_hash} label="PDF Hash" />
                {activeDoc.data_hash && <HashChip value={activeDoc.data_hash} label="Terms Hash" />}
                {activeDoc.ledger_status !== 'Registered' && (
                  <StatusBadge
                    value={activeDoc.ledger_status === 'Failed' ? 'SyncFailed' : 'SyncPending'}
                  />
                )}
                {activeDoc.precheck_status && activeDoc.precheck_status !== 'NotRun' && (
                  <StatusBadge
                    value={activeDoc.precheck_status}
                    label={PRECHECK_LABELS[activeDoc.precheck_status] ?? activeDoc.precheck_status}
                  />
                )}
                {activeDoc.waived_by_buyer && (
                  <StatusBadge value="Attested" label="Buyer Waived" />
                )}
              </div>

              {activeDoc.discrepancy_summary && (
                <div className="rounded border border-red-200 bg-red-50 px-2.5 py-2 text-[11px] text-red-900 space-y-1">
                  <div>
                    <strong>Mismatch found:</strong> {activeDoc.discrepancy_summary}
                  </div>
                  {activeDoc.waived_by_buyer && activeDoc.waiver_note ? (
                    <div className="text-emerald-800">
                      <strong>Buyer waiver:</strong> {activeDoc.waiver_note}
                    </div>
                  ) : (
                    <div className="text-red-700 font-medium">
                      Next step: Buyer must accept/waive this mismatch, or Exporter must upload a corrected PDF before approval.
                    </div>
                  )}
                </div>
              )}

              {activeDoc.rejection_reason && (
                <div className="rounded border border-red-200 bg-red-50 px-2.5 py-1.5 text-[11px] text-red-800">
                  <strong>Rejection reason:</strong> {activeDoc.rejection_reason}
                  <div className="mt-0.5 text-red-700">
                    Next step: Upload a corrected PDF or re-review after resolving the issue.
                  </div>
                </div>
              )}

              {activeDoc.content_check_note && !activeDoc.discrepancy_summary && (
                <div
                  className={`rounded border px-2 py-1 text-[11px] ${
                    activeDoc.requires_manual_review
                      ? 'border-amber-200 bg-amber-50 text-amber-800'
                      : 'border-emerald-200 bg-emerald-50/60 text-emerald-800'
                  }`}
                >
                  {activeDoc.content_check_note}
                </div>
              )}

              {fileMissing && (
                <div className="rounded border border-amber-300 bg-amber-50 px-2.5 py-1.5 text-[11px] text-amber-900">
                  <strong>File Missing on Server:</strong> Re-upload this PDF to restore preview and verification.
                </div>
              )}

              {(activeDoc.ledger_tx_id || activeDoc.attest_tx_id) && (
                <div className="flex flex-wrap gap-2 pt-0.5">
                  {activeDoc.ledger_tx_id && <HashChip value={activeDoc.ledger_tx_id} label="Record Tx" />}
                  {activeDoc.attest_tx_id && <HashChip value={activeDoc.attest_tx_id} label="Sign-off Tx" />}
                </div>
              )}
            </div>
          ) : (
            <div className="mt-3 rounded-lg border border-dashed border-slate-200 bg-slate-50/40 p-3 text-xs text-slate-500">
              {docType === 'LC'
                ? 'Next step: The assigned Trade Bank anchors LC terms and the official LC PDF.'
                : 'Next step: The Exporter uploads this PDF for review and approval.'}
            </div>
          )}
        </div>

        <div className="border-t border-slate-100 pt-3 flex flex-wrap items-center justify-between gap-2">
          {canUpload && (
            <div className="flex flex-wrap items-center gap-2 w-full">
              <label className="flex-1 min-w-[160px] inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-slate-50 px-3 py-1.5 text-xs text-slate-700 hover:bg-slate-100 cursor-pointer truncate">
                <FileUp className="h-3.5 w-3.5 text-slate-500 shrink-0" />
                <span className="truncate">{selectedFile ? selectedFile.name : 'Choose PDF file...'}</span>
                <input
                  type="file"
                  accept=".pdf,application/pdf"
                  className="sr-only"
                  onChange={(e) => onSelectFile(e.target.files?.[0])}
                />
              </label>

              <Button
                size="sm"
                variant={activeDoc ? 'outline' : 'primary'}
                disabled={!selectedFile || uploading}
                onClick={onUpload}
              >
                <Upload className="h-3.5 w-3.5" />
                {uploading ? 'Uploading...' : activeDoc ? 'Upload Revised PDF' : 'Upload PDF'}
              </Button>
            </div>
          )}

          <div className="flex flex-wrap items-center gap-2 ml-auto">
            {activeDoc && (
              <Button size="sm" variant="outline" disabled={viewingFile} onClick={() => void handleViewPdf()}>
                <Eye className="h-3.5 w-3.5" />
                {viewingFile ? 'Opening...' : 'View PDF'}
              </Button>
            )}

            {canRetryLedger && (
              <Button
                size="sm"
                variant="outline"
                disabled={busyAction}
                title="Re-send pending document record to the tamper-proof ledger"
                onClick={onRetryLedger}
              >
                <RefreshCw className="h-3.5 w-3.5" />
                Retry Sync
              </Button>
            )}

            {canAnchorLc && onAnchorLc && (
              <Button
                size="sm"
                variant={activeDoc ? 'outline' : 'primary'}
                disabled={busyAction}
                title="Record structured LC terms and official PDF fingerprint on the ledger"
                onClick={onAnchorLc}
              >
                <Landmark className="h-3.5 w-3.5" />
                {activeDoc ? 'Amend LC' : 'Issue & Anchor LC'}
              </Button>
            )}

            {canWaive && onWaive && hasDiscrepancy && (
              <Button size="sm" variant="outline" disabled={busyAction} onClick={onWaive}>
                <ShieldCheck className="h-3.5 w-3.5" />
                Waive Mismatch
              </Button>
            )}

            {canAttest && activeDoc && (
              <>
                {!isApproved && (
                  <Button
                    size="sm"
                    variant="success"
                    disabled={busyAction || hasDiscrepancy}
                    title={
                      hasDiscrepancy
                        ? 'Blocked until buyer waives the mismatch or exporter uploads a corrected PDF'
                        : 'Approve and sign off this document'
                    }
                    onClick={onAttest}
                  >
                    <ShieldCheck className="h-3.5 w-3.5" />
                    Approve
                  </Button>
                )}
                <Button size="sm" variant="danger" disabled={busyAction} onClick={onReject}>
                  <XCircle className="h-3.5 w-3.5" />
                  {isApproved ? 'Revoke' : 'Reject'}
                </Button>
              </>
            )}

            {canVerify && activeDoc && (
              <Link to={`/verify?shipmentId=${shipmentId}&docId=${activeDoc.id}`}>
                <Button size="sm" variant="outline">
                  <FileCheck2 className="h-3.5 w-3.5" />
                  Verify
                </Button>
              </Link>
            )}
          </div>
        </div>
      </Card>

      <Modal
        open={Boolean(previewUrl)}
        title={`PDF Preview — ${DOCUMENT_LABELS[docType]}`}
        onClose={closePreview}
        maxWidth="max-w-4xl"
      >
        {previewUrl && (
          <div className="space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
              <span className="text-slate-600 truncate">{activeDoc?.file_name}</span>
              <div className="flex items-center gap-2 shrink-0">
                <a href={previewUrl} download={activeDoc?.file_name ?? 'document.pdf'}>
                  <Button size="sm" variant="outline">
                    <Download className="h-3.5 w-3.5" />
                    Download
                  </Button>
                </a>
                <a href={previewUrl} target="_blank" rel="noopener noreferrer">
                  <Button size="sm" variant="outline">
                    <ExternalLink className="h-3.5 w-3.5" />
                    Open in Tab
                  </Button>
                </a>
              </div>
            </div>
            <iframe
              src={previewUrl}
              title={activeDoc?.file_name ?? 'PDF preview'}
              className="w-full h-[68vh] rounded-lg border border-slate-200 bg-slate-100"
            />
          </div>
        )}
      </Modal>
    </>
  );
}
