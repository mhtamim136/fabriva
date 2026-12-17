import { Link } from 'react-router-dom';
import {
  FileCheck2,
  Landmark,
  Package,
  ShieldCheck,
  Ship,
  UserCog,
} from 'lucide-react';
import { useAuth } from '../auth/AuthContext';
import { Button, Card } from '../components/ui';
import { getTimeGreeting } from '../lib/utils';

const JOURNEY_STEPS = [
  { label: '1. Book Order', who: 'Exporter', role: 'Exporter', icon: Package },
  { label: '2. Upload 5 PDFs', who: 'Exporter', role: 'Exporter', icon: Ship },
  { label: '3. Bank & Port OK', who: 'Bank & Admin', role: 'BankAdmin', icon: Landmark },
  { label: '4. Verify & Deliver', who: 'Buyer', role: 'Buyer', icon: FileCheck2 },
];

export function DashboardPage() {
  const { user } = useAuth();

  return (
    <div className="space-y-6">
      <div className="relative overflow-hidden rounded-2xl bg-[#0B2239] bg-gradient-to-r from-[#091A2B] via-[#103050] to-[#174672] p-5 sm:p-6 text-white shadow-sm">
        <div className="maritime-grid pointer-events-none absolute inset-0" />
        <div className="relative z-10 flex flex-wrap items-center justify-between gap-6">
          <div className="max-w-xl">
            <div className="inline-flex items-center gap-1.5 rounded-full bg-white/10 border border-white/15 px-3 py-0.5 text-xs text-blue-100 mb-3">
              <ShieldCheck className="h-3.5 w-3.5 text-emerald-300" />
              {user?.role} Desk
            </div>
            <h1 className="text-xl sm:text-2xl font-bold tracking-tight text-white">
              {getTimeGreeting()}, {user?.name}
            </h1>
            <p className="mt-1.5 text-sm text-slate-200">
              Monitor export documents, approvals, and verification records across shipments.
            </p>
            <div className="mt-4 flex flex-wrap gap-2.5">
              {user?.role !== 'Admin' && (
                <Link to="/verify">
                  <Button
                    variant="outline"
                    size="sm"
                    className="bg-white/10 border-white/25 text-white hover:bg-white/20"
                  >
                    Verify a PDF
                  </Button>
                </Link>
              )}
              <Link to="/profile">
                <Button variant="primary" size="sm">
                  <UserCog className="h-3.5 w-3.5" />
                  Profile &amp; Security
                </Button>
              </Link>
            </div>
          </div>
        </div>
      </div>

      <Card className="p-4">
        <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-400 mb-3">
          How FABRIVA Clearance Works
        </div>
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2.5">
          {JOURNEY_STEPS.map((step) => {
            const Icon = step.icon;
            const active =
              (user?.role === 'Exporter' && step.role === 'Exporter') ||
              ((user?.role === 'Bank' || user?.role === 'Admin') && step.role === 'BankAdmin') ||
              (user?.role === 'Buyer' && step.role === 'Buyer');
            return (
              <div
                key={step.label}
                className={`flex items-center gap-3 rounded-xl border px-3.5 py-2.5 ${
                  active
                    ? 'border-blue-200 bg-blue-50/70'
                    : 'border-slate-200/80 bg-slate-50/60'
                }`}
              >
                <div
                  className={`rounded-lg p-2 shrink-0 ${
                    active ? 'bg-[#2563EB] text-white' : 'bg-white border border-slate-200 text-slate-500'
                  }`}
                >
                  <Icon className="h-4 w-4" />
                </div>
                <div className="min-w-0">
                  <div className="text-xs font-semibold text-slate-900 truncate">{step.label}</div>
                  <div className="text-[11px] text-slate-500">
                    Handled by {step.who}
                    {active ? ' (You)' : ''}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      </Card>

      <Card className="p-5 flex flex-col justify-between gap-5">
        <div className="rounded-xl bg-slate-50 border border-slate-200 p-3.5 text-xs text-slate-600 space-y-1">
          <div className="font-semibold text-slate-900">Your Role Responsibilities</div>
          <p className="leading-relaxed">
            {user?.role === 'Exporter'
              ? 'Manage buyers and export orders, upload all 5 shipping PDFs, and dispatch shipments once every document is approved.'
              : user?.role === 'Bank'
                ? 'Review uploaded Letter of Credit files, approve or reject them, and verify PDF authenticity.'
                : user?.role === 'Admin'
                  ? 'Review and approve Commercial Invoice, Packing List, Bill of Lading, and Certificate of Origin files, and manage team accounts.'
                  : 'Verify received PDFs against original records and confirm delivery when cargo arrives.'}
          </p>
        </div>
      </Card>
    </div>
  );
}
