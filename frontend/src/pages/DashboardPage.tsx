import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import {
  Anchor,
  ArrowRight,
  Building2,
  CheckCircle2,
  Clock,
  FileCheck2,
  Landmark,
  Package,
  ShieldCheck,
  Ship,
} from 'lucide-react';
import { dashboardApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ComplianceBar } from '../components/RouteTrack';
import { Button, Card, Skeleton, StatusBadge } from '../components/ui';
import { formatDate, getTimeGreeting } from '../lib/utils';

const JOURNEY_STEPS = [
  { label: '1. Book Order', who: 'Exporter', role: 'Exporter', icon: Package },
  { label: '2. Anchor LC & PDFs', who: 'Bank & Exporter', role: 'BankExporter', icon: Ship },
  { label: '3. Bank & Port OK', who: 'Bank & Admin', role: 'BankAdmin', icon: Landmark },
  { label: '4. Verify & Deliver', who: 'Buyer', role: 'Buyer', icon: FileCheck2 },
];

export function DashboardPage() {
  const { user } = useAuth();
  const canViewBuyers = user?.role === 'Exporter' || user?.role === 'Admin';
  const canViewOrders = user?.role === 'Exporter' || user?.role === 'Buyer' || user?.role === 'Admin';

  const summaryQuery = useQuery({
    queryKey: ['dashboard-summary'],
    queryFn: dashboardApi.getSummary,
  });

  const summary = summaryQuery.data;
  const isLoading = summaryQuery.isLoading;
  const shipmentsTotal = summary?.activeShipmentsCount ?? 0;
  const deliveredTotal = summary?.deliveredShipmentsCount ?? 0;
  const ordersTotal = summary?.ordersCount ?? 0;
  const ordersInProduction = summary?.ordersInProductionCount ?? 0;
  const buyersTotal = summary?.buyersCount ?? 0;
  const totalSlots = summary?.totalDocSlots ?? 0;
  const approvedSlots = summary?.approvedSlots ?? 0;
  const uploadedSlots = summary?.uploadedSlots ?? 0;
  const pendingSlots = summary?.pendingSlots ?? 0;
  const readinessPct = summary?.readinessPct ?? 0;
  const readyToLoadCount = summary?.readyToLoadCount ?? 0;
  const readyToDispatchCount = summary?.readyToDispatchCount ?? 0;
  const dispatchedToConfirmCount = summary?.dispatchedToConfirmCount ?? 0;
  const actionQueue = summary?.actionQueue ?? [];
  const actionQueueTotal = summary?.actionQueueTotalCount ?? actionQueue.length;

  const kpis = [
    {
      label: 'Active Shipments',
      value: shipmentsTotal,
      to: '/shipments',
      icon: Anchor,
      tone: 'text-[#2563EB] bg-blue-50',
    },
    {
      label: user?.role === 'Buyer' ? 'In Transit to Confirm' : user?.role === 'Admin' ? 'Ready to Load (3/3)' : 'Ready to Dispatch',
      value:
        user?.role === 'Buyer'
          ? dispatchedToConfirmCount
          : user?.role === 'Admin'
            ? readyToLoadCount
            : readyToDispatchCount,
      to: '/shipments',
      icon: CheckCircle2,
      tone: 'text-emerald-700 bg-emerald-50',
    },
    ...(canViewOrders
      ? [
          {
            label: 'Orders in Production',
            value: ordersInProduction,
            to: '/orders',
            icon: Package,
            tone: 'text-indigo-700 bg-indigo-50',
          },
          {
            label: 'Total Export Orders',
            value: ordersTotal,
            to: '/orders',
            icon: Package,
            tone: 'text-sky-700 bg-sky-50',
          },
        ]
      : []),
    ...(canViewBuyers
      ? [
          {
            label: 'Registered Buyers',
            value: buyersTotal,
            to: '/buyers',
            icon: Building2,
            tone: 'text-amber-700 bg-amber-50',
          },
        ]
      : []),
  ];

  const queueTitle =
    user?.role === 'Bank'
      ? 'Waiting for Bank Review (LC / CI / PL)'
      : user?.role === 'Admin'
        ? 'Waiting for Port Authority Approval'
        : user?.role === 'Buyer'
          ? 'Dispatched Shipments to Confirm'
          : 'Shipments in Preparation';

  const summaryHint =
    actionQueueTotal > 0
      ? `You have ${actionQueueTotal} shipment${actionQueueTotal === 1 ? '' : 's'} needing attention today.`
      : 'All active items in your queue are up to date.';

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
            <p className="mt-1.5 text-sm text-slate-200">{summaryHint}</p>
            <div className="mt-4 flex flex-wrap gap-2.5">
              <Link to="/shipments">
                <Button variant="primary" size="sm">
                  View Shipments
                  <ArrowRight className="h-3.5 w-3.5" />
                </Button>
              </Link>
              {canViewOrders && (
                <Link to="/orders">
                  <Button
                    variant="outline"
                    size="sm"
                    className="bg-white/10 border-white/25 text-white hover:bg-white/20"
                  >
                    <Package className="h-3.5 w-3.5" />
                    Export Orders
                  </Button>
                </Link>
              )}
              <Link to="/verify">
                <Button
                  variant="outline"
                  size="sm"
                  className="bg-white/10 border-white/25 text-white hover:bg-white/20"
                >
                  Verify a PDF
                </Button>
              </Link>
            </div>
          </div>

          <div className="flex items-center gap-4 rounded-xl bg-white/10 border border-white/15 px-4 sm:px-5 py-3.5 w-full sm:w-auto">
            <svg width="60" height="60" viewBox="0 0 64 64" className="shrink-0">
              <circle cx="32" cy="32" r="26" fill="none" stroke="rgba(255,255,255,0.18)" strokeWidth="6" />
              <circle
                cx="32"
                cy="32"
                r="26"
                fill="none"
                stroke="#34D399"
                strokeWidth="6"
                strokeLinecap="round"
                strokeDasharray={`${(readinessPct / 100) * 163.36} 163.36`}
                transform="rotate(-90 32 32)"
              />
              <text x="32" y="36" textAnchor="middle" fill="#FFFFFF" fontSize="13" fontWeight="600">
                {readinessPct}%
              </text>
            </svg>
            <div>
              <div className="text-xs text-slate-200">Document Clearance</div>
              <div className="text-lg font-semibold tabular-nums mt-0.5 text-white">
                {approvedSlots} / {totalSlots} Approved
              </div>
              <div className="text-[11px] text-emerald-300">Across all shipments</div>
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

      <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 sm:gap-4">
        {kpis.map((kpi) => {
          const Icon = kpi.icon;
          return (
            <Link key={kpi.label} to={kpi.to} className="group">
              <Card className="p-4 sm:p-5 flex items-center justify-between gap-2 group-hover:border-blue-300 transition-colors h-full">
                <div>
                  <div className="text-xs font-medium text-slate-500">{kpi.label}</div>
                  <div className="mt-1.5 text-2xl font-bold text-slate-900 tabular-nums">
                    {isLoading ? <Skeleton className="h-7 w-12" /> : kpi.value}
                  </div>
                  {kpi.label === 'Active Shipments' && !isLoading && deliveredTotal > 0 && (
                    <div className="text-[11px] text-slate-400 mt-0.5">+ {deliveredTotal} delivered</div>
                  )}
                </div>
                <div className={`rounded-xl p-2.5 shrink-0 ${kpi.tone}`}>
                  <Icon className="h-5 w-5" />
                </div>
              </Card>
            </Link>
          );
        })}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <Card className="lg:col-span-2">
          <div className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
            <div className="flex items-center gap-2">
              <Clock className="h-4 w-4 text-[#2563EB]" />
              <h2 className="text-sm font-semibold text-slate-900">{queueTitle}</h2>
            </div>
            <span className="text-xs text-slate-500 tabular-nums">{actionQueueTotal} item(s)</span>
          </div>

          {summaryQuery.isLoading ? (
            <div className="p-6 text-sm text-slate-500">Loading shipments...</div>
          ) : actionQueue.length === 0 ? (
            <div className="p-6 flex flex-wrap items-center justify-between gap-3 text-sm text-slate-500">
              <span>No pending items in your queue right now.</span>
              <Link to="/shipments">
                <Button size="sm" variant="outline">Browse All Shipments</Button>
              </Link>
            </div>
          ) : (
            <div className="divide-y divide-slate-200">
              {actionQueue.map((s) => (
                <div
                  key={s.id}
                  className="flex flex-wrap items-center justify-between gap-4 px-5 py-4 hover:bg-slate-50/80"
                >
                  <div className="min-w-[200px]">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-mono text-sm font-semibold text-slate-900">
                        {s.shipment_number}
                      </span>
                      <StatusBadge value={s.status} />
                      <span className="font-mono text-xs text-slate-500">{s.order_number}</span>
                    </div>
                    <div className="mt-1 text-xs text-slate-500">
                      {s.buyer_name ? <><strong className="text-slate-700">{s.buyer_name}</strong> · </> : null}
                      {s.port_of_loading || 'Origin Port'} → {s.port_of_discharge || 'Destination Port'} · ETD{' '}
                      {formatDate(s.etd)}
                    </div>
                  </div>

                  <div className="flex items-center gap-4 w-full sm:w-auto justify-between sm:justify-end">
                    <div className="w-36 sm:w-40">
                      <ComplianceBar checklist={s.checklist} />
                    </div>
                    <Link to={`/shipments/${s.id}`}>
                      <Button size="sm" variant="outline">
                        Open
                        <ArrowRight className="h-3.5 w-3.5" />
                      </Button>
                    </Link>
                  </div>
                </div>
              ))}
              {actionQueueTotal > actionQueue.length && (
                <div className="px-5 py-3 bg-slate-50/60 flex items-center justify-between text-xs text-slate-600">
                  <span>Showing {actionQueue.length} of {actionQueueTotal} waiting shipments</span>
                  <Link to="/shipments" className="font-semibold text-[#2563EB] hover:underline">
                    View all in Shipments →
                  </Link>
                </div>
              )}
            </div>
          )}
        </Card>

        <Card className="p-5 flex flex-col justify-between gap-5">
          <div>
            <h2 className="text-sm font-semibold text-slate-900">Document Status Summary</h2>
            <p className="text-xs text-slate-500 mt-1">Across all active shipment slots</p>

            <div className="mt-5 space-y-3.5 text-xs">
              {[
                { label: 'Approved & Cleared', count: approvedSlots, color: 'bg-emerald-500' },
                { label: 'Uploaded (Awaiting Approval)', count: uploadedSlots, color: 'bg-amber-400' },
                { label: 'Waiting for Upload', count: pendingSlots, color: 'bg-slate-300' },
              ].map((row) => {
                const pct = totalSlots > 0 ? Math.round((row.count / totalSlots) * 100) : 0;
                return (
                  <div key={row.label}>
                    <div className="flex justify-between mb-1">
                      <span className="text-slate-600 font-medium">{row.label}</span>
                      <span className="font-mono text-slate-900 tabular-nums">
                        {row.count} ({pct}%)
                      </span>
                    </div>
                    <div className="h-2 rounded-full bg-slate-100 overflow-hidden">
                      <div className={`h-full rounded-full ${row.color}`} style={{ width: `${pct}%` }} />
                    </div>
                  </div>
                );
              })}
            </div>
          </div>

          <div className="rounded-xl bg-slate-50 border border-slate-200 p-3.5 text-xs text-slate-600 space-y-1">
            <div className="font-semibold text-slate-900">Your Role Responsibilities</div>
            <p className="leading-relaxed">
              {user?.role === 'Exporter'
                ? 'Manage buyers and export orders, upload Commercial Invoice, Packing List, Bill of Lading, and Certificate of Origin PDFs, and dispatch shipments once all 5 documents are attested.'
                : user?.role === 'Bank'
                  ? 'Anchor Letters of Credit for assigned orders, review and approve/reject Commercial Invoice and Packing List PDFs, and verify document authenticity.'
                  : user?.role === 'Admin'
                    ? 'Approve pre-loading clearance (LC, CI, PL), review and approve Bill of Lading and Certificate of Origin PDFs, manage buyers/banks/users, and monitor failed ledger outbox retries.'
                    : 'Verify received PDFs against original records, review or waive discrepancies when authorized, and confirm delivery when cargo arrives.'}
            </p>
          </div>
        </Card>
      </div>
    </div>
  );
}
