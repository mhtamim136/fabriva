import { useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Anchor,
  Award,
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
import { formatDateTime } from '../lib/utils';
import type { ChecklistStatus, DocumentDto, DocumentType } from '../types/api';
import { DOCUMENT_LABELS } from '../types/api';
import { useToast } from './ToastProvider';
import { Button, Card, HashChip, StatusBadge } from './ui';

const DOC_ICONS: Record<DocumentType, typeof Landmark> = {
  LC: Landmark,
  CommercialInvoice: ReceiptText,
  PackingList: PackageCheck,
  BillOfLading: Anchor,
  CertificateOfOrigin: Award,
};

function accentClass(status: ChecklistStatus, rejected: boolean) {
  if (rejected) return 'border-l-4 border-l-red-500';
  if (status === 'Attested') return 'border-l-4 border-l-emerald-500';
  if (status === 'Uploaded') return 'border-l-4 border-l-amber-500';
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
  const Icon = DOC_ICONS[docType];
  const isRejected = activeDoc?.attest_status === 'Rejected';
  const hasDiscrepancy = activeDoc?.precheck_status === 'Failed' && !activeDoc.waived_by_buyer;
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
            msg = 'Stored PDF file is missing on this server. Please ask the exporter or bank to re-upload it.';
          } else if (data?.message) {
            msg = String(data.message);
          }
        } catch {
          if (res.status === 404) setFileMissing(true);
        }
        notify(msg, 'error');
        return;
      }
      setFileMissing(false);
      const blob = await res.blob();
      const blobUrl = URL.createObjectURL(blob);
      window.open(blobUrl, '_blank', 'noopener,noreferrer');
      setTimeout(() => URL.revokeObjectURL(blobUrl), 60_000);
    } catch {
      notify('Unable to load PDF file right now. Please try again.', 'error');
    } finally {
      setViewingFile(false);
    }
  };

  return (
    <Card className={`p-4 flex flex-col justify-between gap-3.5 ${accentClass(checklistStatus, isRejected)}`}>
      <div>
        <div className="flex items-start justify-between gap-2">
          <div className="flex items-start gap-2.5">
            <div className="rounded-lg bg-slate-100 p-2 text-[#0B2239] shrink-0">
              <Icon className="h-4 w-4" />
            </div>
            <div>
              <div className="text-sm font-semibold text-slate-900">{DOCUMENT_LABELS[docType]}</div>
              <div className="text-xs text-slate-500 mt-0.5">
                Approved by: <span className="font-medium text-slate-700">{approverLabel}</span>
              </div>
            </div>
          </div>

          <div className="flex items-center gap-1.5">
            <StatusBadge value={checklistStatus} />
            {isRejected && <StatusBadge value="Rejected" />}
          </div>
        </div>

        {activeDoc ? (
          <div className="mt-3 rounded-lg border border-slate-200 bg-slate-50/80 p-3 space-y-2 text-xs">
            <div className="flex items-center justify-between gap-2">
              <span className="font-medium text-slate-800 truncate">{activeDoc.file_name}</span>
              <span className="text-slate-400 shrink-0">{formatDateTime(activeDoc.uploaded_at)}</span>
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <HashChip value={activeDoc.file_hash} label="PDF SHA-256" />
              {activeDoc.data_hash && <HashChip value={activeDoc.data_hash} label="Data SHA-256" />}
              <StatusBadge value={activeDoc.ledger_status} />
              {activeDoc.precheck_status && activeDoc.precheck_status !== 'NotRun' && (
                <StatusBadge
                  value={activeDoc.precheck_status}
                  label={`Pre-check: ${activeDoc.precheck_status}`}
                />
              )}
              {activeDoc.waived_by_buyer && (
                <StatusBadge value="Attested" label="Buyer Waived" />
              )}
            </div>

            {activeDoc.discrepancy_summary && (
              <div className="rounded border border-red-200 bg-red-50 px-2 py-1 text-[11px] text-red-800">
                <strong>Discrepancy:</strong> {activeDoc.discrepancy_summary}
                {activeDoc.waived_by_buyer && activeDoc.waiver_note && (
                  <div className="mt-0.5 text-emerald-800">
                    <strong>Waiver:</strong> {activeDoc.waiver_note}
                  </div>
                )}
              </div>
            )}

            {activeDoc.rejection_reason && (
              <div className="rounded border border-red-200 bg-red-50 px-2 py-1 text-[11px] text-red-800">
                <strong>Rejected:</strong> {activeDoc.rejection_reason}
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
                <strong>File Missing on Server:</strong> This PDF could not be loaded. Re-upload it above to restore preview and verification.
              </div>
            )}

            {(activeDoc.ledger_tx_id || activeDoc.attest_tx_id) && (
              <div className="flex flex-wrap gap-2 pt-0.5">
                {activeDoc.ledger_tx_id && <HashChip value={activeDoc.ledger_tx_id} label="Record Tx" />}
                {activeDoc.attest_tx_id && <HashChip value={activeDoc.attest_tx_id} label="Approval Tx" />}
              </div>
            )}
          </div>
        ) : (
          <div className="mt-3 rounded-lg border border-dashed border-slate-200 bg-slate-50/40 p-3 text-xs text-slate-400">
            {docType === 'LC'
              ? 'Waiting for assigned Trade Bank to anchor structured LC terms and PDF.'
              : 'Waiting for exporter to upload this PDF.'}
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
              {uploading ? 'Uploading...' : activeDoc ? 'Replace PDF' : 'Upload PDF'}
            </Button>
          </div>
        )}

        <div className="flex flex-wrap items-center gap-2 ml-auto">
          {activeDoc && (
            <Button size="sm" variant="outline" disabled={viewingFile} onClick={() => void handleViewPdf()}>
              <Eye className="h-3.5 w-3.5" />
              {viewingFile ? 'Opening...' : 'View'}
            </Button>
          )}

          {canRetryLedger && (
            <Button size="sm" variant="outline" disabled={busyAction} onClick={onRetryLedger}>
              <RefreshCw className="h-3.5 w-3.5" />
              Retry Sync
            </Button>
          )}

          {canAnchorLc && onAnchorLc && (
            <Button size="sm" variant="primary" disabled={busyAction} onClick={onAnchorLc}>
              <Landmark className="h-3.5 w-3.5" />
              {activeDoc ? 'Replace LC' : 'Anchor LC'}
            </Button>
          )}

          {canWaive && onWaive && hasDiscrepancy && (
            <Button size="sm" variant="outline" disabled={busyAction} onClick={onWaive}>
              <ShieldCheck className="h-3.5 w-3.5" />
              Waive Discrepancy
            </Button>
          )}

          {canAttest && activeDoc && (
            <>
              {activeDoc.attest_status !== 'Attested' && (
                <Button
                  size="sm"
                  variant="success"
                  disabled={busyAction || hasDiscrepancy}
                  title={hasDiscrepancy ? 'Resolve discrepancy or obtain buyer waiver first' : undefined}
                  onClick={onAttest}
                >
                  <ShieldCheck className="h-3.5 w-3.5" />
                  Approve
                </Button>
              )}
              <Button size="sm" variant="danger" disabled={busyAction} onClick={onReject}>
                <XCircle className="h-3.5 w-3.5" />
                {activeDoc.attest_status === 'Attested' ? 'Revoke' : 'Reject'}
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
  );
}
