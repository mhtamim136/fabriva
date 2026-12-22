import { Anchor, Ship } from 'lucide-react';
import type { ShipmentDocumentDto, ShipmentStatus } from '../types/api';

export function RouteTrack({
  origin,
  destination,
  vessel,
  status,
}: {
  origin: string | null;
  destination: string | null;
  vessel?: string | null;
  status: ShipmentStatus;
}) {
  return (
    <div className="rounded-xl border border-slate-200/80 bg-slate-50/80 px-3.5 sm:px-4 py-3 space-y-2">
      <div className="flex items-center justify-between gap-2 sm:gap-3">
        <div className="min-w-0 max-w-[40%]">
          <div className="text-[10px] uppercase tracking-wider font-medium text-slate-400">
            Origin Port
          </div>
          <div className="text-xs font-semibold text-slate-900 truncate">
            {origin || 'Not assigned'}
          </div>
        </div>

        <div className="flex-1 flex items-center gap-1.5 min-w-[48px] px-1">
          <span className="h-2 w-2 rounded-full bg-[#0B2239] shrink-0" />
          <div className="flex-1 border-t-2 border-dashed border-slate-300 relative flex items-center justify-center">
            <span className="hidden sm:inline-flex -mt-3.5 items-center gap-1 rounded-full bg-white border border-slate-200 px-2 py-0.5 text-[10px] font-medium text-slate-600 shadow-2xs max-w-[140px] truncate">
              <Ship className="h-3 w-3 text-[#2563EB] shrink-0" />
              <span className="truncate">{vessel || 'Awaiting Vessel'}</span>
            </span>
          </div>
          <Anchor
            className={`h-3.5 w-3.5 shrink-0 ${
              status === 'Delivered'
                ? 'text-emerald-600'
                : status === 'Dispatched' || status === 'LoadingApproved'
                  ? 'text-indigo-600'
                  : 'text-slate-400'
            }`}
          />
        </div>

        <div className="min-w-0 max-w-[40%] text-right">
          <div className="text-[10px] uppercase tracking-wider font-medium text-slate-400">
            Destination
          </div>
          <div className="text-xs font-semibold text-slate-900 truncate">
            {destination || 'Not assigned'}
          </div>
        </div>
      </div>

      <div className="sm:hidden flex items-center justify-center">
        <span className="inline-flex items-center gap-1 rounded-full bg-white border border-slate-200 px-2.5 py-0.5 text-[10px] font-medium text-slate-600 max-w-full truncate">
          <Ship className="h-3 w-3 text-[#2563EB] shrink-0" />
          <span className="truncate">{vessel || 'Awaiting Vessel'}</span>
        </span>
      </div>
    </div>
  );
}

export function ComplianceBar({ checklist }: { checklist: ShipmentDocumentDto[] }) {
  const approved = checklist.filter((c) => c.status === 'Attested').length;
  return (
    <div>
      <div className="flex items-center justify-between text-xs mb-1.5">
        <span className="text-slate-500 font-medium">Document Readiness</span>
        <span className="font-mono font-semibold text-slate-900 tabular-nums">{approved} / 5 Approved</span>
      </div>
      <div className="grid grid-cols-5 gap-1.5">
        {checklist.map((item) => (
          <div
            key={item.id}
            title={`${item.document_type}: ${item.status}`}
            className={`h-2 rounded-full transition-colors ${
              item.status === 'Attested'
                ? 'bg-emerald-500'
                : item.status === 'Uploaded'
                  ? 'bg-amber-400'
                  : 'bg-slate-200'
            }`}
          />
        ))}
      </div>
    </div>
  );
}
