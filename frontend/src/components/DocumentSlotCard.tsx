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
  onRetryLedger,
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
  selectedFile: File | undefined;
  uploading: boolean;
  busyAction: boolean;
  onSelectFile: (file: File | undefined) => void;
  onUpload: () => void;
  onAttest: () => void;
  onReject: () => void;
  onRetryLedger: () => void;
}) {
  const Icon = DOC_ICONS[docType];
  const isRejected = activeDoc?.attest_status === 'Rejected';
  const approverLabel = requiredSealBy === 'Bank' ? 'Trade Bank' : 'Port Authority';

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
              <HashChip value={activeDoc.file_hash} label="SHA-256" />
              <StatusBadge value={activeDoc.ledger_status} />
              {activeDoc.requires_manual_review && (
                <StatusBadge value="Pending" label="Manual Review" />
              )}
            </div>

            {activeDoc.content_check_note && (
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

            {(activeDoc.ledger_tx_id || activeDoc.attest_tx_id) && (
              <div className="flex flex-wrap gap-2 pt-0.5">
                {activeDoc.ledger_tx_id && <HashChip value={activeDoc.ledger_tx_id} label="Record Tx" />}
                {activeDoc.attest_tx_id && <HashChip value={activeDoc.attest_tx_id} label="Approval Tx" />}
              </div>
            )}
          </div>
        ) : (
          <div className="mt-3 rounded-lg border border-dashed border-slate-200 bg-slate-50/40 p-3 text-xs text-slate-400">
            Waiting for exporter to upload this PDF.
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
            <a
              href={documentsApi.fileUrl(activeDoc.id)}
              target="_blank"
              rel="noopener noreferrer"
            >
              <Button size="sm" variant="outline">
                <Eye className="h-3.5 w-3.5" />
                View
              </Button>
            </a>
          )}

          {canRetryLedger && (
            <Button size="sm" variant="outline" disabled={busyAction} onClick={onRetryLedger}>
              <RefreshCw className="h-3.5 w-3.5" />
              Retry Sync
            </Button>
          )}

          {canAttest && (
            <>
              <Button size="sm" variant="success" disabled={busyAction} onClick={onAttest}>
                <ShieldCheck className="h-3.5 w-3.5" />
                Approve
              </Button>
              <Button size="sm" variant="danger" disabled={busyAction} onClick={onReject}>
                <XCircle className="h-3.5 w-3.5" />
                Reject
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
