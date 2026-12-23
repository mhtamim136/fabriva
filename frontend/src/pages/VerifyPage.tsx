import { useState, type DragEvent, type FormEvent } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import { AlertTriangle, CheckCircle2, FileCheck2, ShieldAlert, ShieldCheck, Upload } from 'lucide-react';
import { ApiError } from '../api/client';
import { documentsApi, fetchAllPages, shipmentsApi } from '../api/endpoints';
import { SearchableSelect } from '../components/SearchableSelect';
import {
  Button,
  Card,
  FieldLabel,
  HashChip,
  PageHeader,
  StatusBadge,
} from '../components/ui';
import { formatDate, formatDateTime, SHIPMENT_STATUS_LABELS } from '../lib/utils';
import { DOCUMENT_LABELS, type VerifyDocumentResultDto } from '../types/api';

const MAX_BYTES = 10 * 1024 * 1024;

export function VerifyPage() {
  const [searchParams] = useSearchParams();
  const [selectedShipmentId, setSelectedShipmentId] = useState(searchParams.get('shipmentId') ?? '');
  const [selectedDocId, setSelectedDocId] = useState(searchParams.get('docId') ?? '');
  const [file, setFile] = useState<File | null>(null);
  const [dragging, setDragging] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [result, setResult] = useState<VerifyDocumentResultDto | null>(null);

  const shipmentsQuery = useQuery({
    queryKey: ['shipments', 'all'],
    queryFn: () => fetchAllPages(shipmentsApi.getAll),
  });

  const shipments = shipmentsQuery.data ?? [];
  const effectiveShipmentId =
    selectedShipmentId && shipments.some((s) => s.id === selectedShipmentId)
      ? selectedShipmentId
      : '';

  const docsQuery = useQuery({
    queryKey: ['shipment-docs', effectiveShipmentId],
    queryFn: () => documentsApi.getByShipment(effectiveShipmentId),
    enabled: Boolean(effectiveShipmentId),
  });

  const activeDocs = (docsQuery.data ?? []).filter((d) => !d.is_replaced);
  const effectiveDocId =
    selectedDocId && activeDocs.some((d) => d.id === selectedDocId)
      ? selectedDocId
      : '';

  const handleDrop = (e: DragEvent<HTMLLabelElement>) => {
    e.preventDefault();
    setDragging(false);
    const dropped = e.dataTransfer.files?.[0];
    if (dropped) {
      setFile(dropped);
      setError(null);
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setResult(null);

    if (!effectiveDocId) {
      setError('Select an uploaded document to verify.');
      return;
    }
    if (!file || file.size === 0) {
      setError('Select a non-empty file to verify.');
      return;
    }
    if (file.size > MAX_BYTES) {
      setError('File size must not exceed 10 MB.');
      return;
    }

    setSubmitting(true);
    try {
      const res = await documentsApi.verify(effectiveDocId, file);
      setResult(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Verification failed.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Verify Document"
        subtitle="Compare any trade PDF copy against the original record to confirm its authenticity."
      />

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
        <Card className="p-5 sm:p-6 lg:col-span-7">
          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <FieldLabel label="1. Select Shipment" required />
                <SearchableSelect
                  required
                  value={effectiveShipmentId}
                  onChange={(val) => {
                    setSelectedShipmentId(val);
                    setSelectedDocId('');
                    setResult(null);
                  }}
                  placeholder="Search shipment #, buyer, or route..."
                  searchPlaceholder="Search SHP #, order #, buyer, port..."
                  options={shipments.map((s) => ({
                    value: s.id,
                    label: s.shipment_number,
                    subtitle: `${s.buyer_name || s.order_number} · ${s.port_of_loading || 'Origin'} → ${s.port_of_discharge || 'Dest'} · ETD ${formatDate(s.etd)}`,
                    badge: SHIPMENT_STATUS_LABELS[s.status] ?? s.status,
                    searchText: `${s.shipment_number} ${s.order_number} ${s.buyer_name ?? ''} ${s.port_of_loading ?? ''} ${s.port_of_discharge ?? ''} ${s.product_description ?? ''}`,
                  }))}
                />
              </div>

              <div>
                <FieldLabel label="2. Select Document" required />
                <SearchableSelect
                  required
                  disabled={!effectiveShipmentId || activeDocs.length === 0}
                  value={effectiveDocId}
                  onChange={(val) => {
                    setSelectedDocId(val);
                    setResult(null);
                  }}
                  placeholder={
                    !effectiveShipmentId
                      ? 'Select a shipment first'
                      : activeDocs.length === 0
                        ? 'No uploaded documents yet'
                        : 'Search and select document...'
                  }
                  searchPlaceholder="Search document type or file name..."
                  options={activeDocs.map((d) => ({
                    value: d.id,
                    label: DOCUMENT_LABELS[d.document_type],
                    subtitle: `${d.file_name} · ${formatDateTime(d.uploaded_at)}`,
                    badge: d.attest_status === 'Attested' ? 'Approved' : d.attest_status === 'Rejected' ? 'Rejected' : 'Pending',
                  }))}
                />
              </div>
            </div>

            <div>
              <FieldLabel label="3. Upload Copy to Check" required />
              <label
                onDragOver={(e) => {
                  e.preventDefault();
                  setDragging(true);
                }}
                onDragLeave={() => setDragging(false)}
                onDrop={handleDrop}
                className={`flex flex-col items-center justify-center rounded-xl border-2 border-dashed px-6 py-9 text-center transition-colors cursor-pointer ${
                  dragging
                    ? 'border-[#2563EB] bg-blue-50/70'
                    : 'border-slate-300 bg-slate-50/70 hover:border-[#2563EB]'
                }`}
              >
                <div className="rounded-full bg-white p-3 border border-slate-200 mb-3">
                  <Upload className="h-5 w-5 text-[#2563EB]" />
                </div>
                <span className="text-sm font-medium text-slate-800 break-all">
                  {file ? file.name : 'Drop PDF here or click to browse'}
                </span>
                <span className="text-xs text-slate-500 mt-1">
                  {file ? `${(file.size / 1024).toFixed(1)} KB selected` : 'Supports PDF files up to 10 MB'}
                </span>
                <input
                  type="file"
                  accept=".pdf,application/pdf"
                  className="sr-only"
                  onChange={(e) => {
                    setFile(e.target.files?.[0] ?? null);
                    setError(null);
                  }}
                />
              </label>
            </div>

            {error && (
              <div className="rounded-lg border border-red-200 bg-red-50 px-3.5 py-2.5 text-sm text-red-700">
                {error}
              </div>
            )}

            <div className="flex justify-end">
              <Button type="submit" disabled={submitting || !effectiveDocId || !file} className="w-full sm:w-auto">
                <FileCheck2 className="h-4 w-4" />
                {submitting ? 'Checking File...' : 'Check Authenticity'}
              </Button>
            </div>
          </form>
        </Card>

        <Card className="p-5 sm:p-6 lg:col-span-5">
          {!result ? (
            <div className="text-center py-8 space-y-3">
              <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-slate-100 text-[#0B2239]">
                <ShieldCheck className="h-6 w-6" />
              </div>
              <h3 className="text-sm font-semibold text-slate-900">Verification Report</h3>
              <p className="text-xs text-slate-500 max-w-xs mx-auto leading-relaxed">
                Select a document and upload a PDF copy to check whether it matches the original file and
                has been approved.
              </p>
            </div>
          ) : (
            <div className="space-y-4">
              <div
                className={`rounded-xl border-2 p-4 ${
                  result.status === 'VerifiedOnLedger'
                    ? 'border-emerald-300 bg-emerald-50/70'
                    : result.status === 'NotAttested' || result.status === 'LedgerUnavailable_CacheOnly'
                      ? 'border-amber-300 bg-amber-50/70'
                      : result.status === 'Superseded'
                        ? 'border-slate-300 bg-slate-100'
                        : 'border-red-300 bg-red-50/70'
                }`}
              >
                <div className="flex items-start gap-3">
                  {result.status === 'VerifiedOnLedger' ? (
                    <CheckCircle2 className="h-6 w-6 text-emerald-600 mt-0.5 shrink-0" />
                  ) : result.status === 'NotAttested' || result.status === 'LedgerUnavailable_CacheOnly' ? (
                    <AlertTriangle className="h-6 w-6 text-amber-600 mt-0.5 shrink-0" />
                  ) : (
                    <ShieldAlert className="h-6 w-6 text-red-600 mt-0.5 shrink-0" />
                  )}
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <StatusBadge value={result.status} />
                      <StatusBadge value={result.verification_source} />
                    </div>
                    <p className="mt-2 text-sm font-medium text-slate-900">{result.message}</p>
                  </div>
                </div>
              </div>

              <div className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-slate-50/60 px-4 text-xs">
                <div className="py-2.5 flex justify-between">
                  <span className="text-slate-500">File Fingerprint</span>
                  <span className="font-semibold text-slate-900">
                    {result.hash_matches ? 'MATCH' : 'MISMATCH'}
                  </span>
                </div>
                <div className="py-2.5 flex justify-between">
                  <span className="text-slate-500">Issuer Approval</span>
                  <span className="font-semibold text-slate-900">
                    {result.attested ? 'Approved' : 'Pending'}
                  </span>
                </div>
                <div className="py-2.5 flex items-center justify-between gap-2">
                  <span className="text-slate-500">File SHA-256</span>
                  <HashChip value={result.computed_hash} />
                </div>
                <div className="py-2.5 flex justify-between">
                  <span className="text-slate-500">Checked At</span>
                  <span className="text-slate-700">{formatDateTime(result.verified_at)}</span>
                </div>
              </div>
            </div>
          )}
        </Card>
      </div>
    </div>
  );
}
