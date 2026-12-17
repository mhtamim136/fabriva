import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import {
  Building2,
  FileCheck2,
  Landmark,
  Package,
  ShieldCheck,
  Ship,
  UserCog,
} from 'lucide-react';
import { buyersApi, ordersApi } from '../api/endpoints';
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
  const canViewBuyers = user?.role === 'Exporter' || user?.role === 'Admin';
  const canViewOrders = user?.role === 'Exporter' || user?.role === 'Buyer' || user?.role === 'Admin';

  const ordersQuery = useQuery({
    queryKey: ['orders'],
    queryFn: ordersApi.getAll,
    enabled: canViewOrders,
  });

  const buyersQuery = useQuery({
    queryKey: ['buyers'],
    queryFn: buyersApi.getAll,
    enabled: canViewBuyers,
  });

  const orders = ordersQuery.data ?? [];
  const buyers = buyersQuery.data ?? [];

  const kpis = [
    ...(canViewOrders
      ? [
          {
            label: 'Export Orders',
            value: orders.length,
            to: '/orders',
            icon: Package,
            tone: 'text-indigo-700 bg-indigo-50',
          },
        ]
      : []),
    ...(canViewBuyers
      ? [
          {
            label: 'Registered Buyers',
            value: buyers.length,
            to: '/buyers',
            icon: Building2,
            tone: 'text-amber-700 bg-amber-50',
          },
        ]
      : []),
  ];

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
              Manage registered buyers, purchase orders, and clearance preparation in one place.
            </p>
            <div className="mt-4 flex flex-wrap gap-2.5">
              {canViewOrders && (
                <Link to="/orders">
                  <Button variant="primary" size="sm">
                    <Package className="h-3.5 w-3.5" />
                    Export Orders
                  </Button>
                </Link>
              )}
              <Link to="/profile">
                <Button
                  variant="outline"
                  size="sm"
                  className="bg-white/10 border-white/25 text-white hover:bg-white/20"
                >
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

      {kpis.length > 0 && (
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 sm:gap-4">
          {kpis.map((kpi) => {
            const Icon = kpi.icon;
            return (
              <Link key={kpi.label} to={kpi.to} className="group">
                <Card className="p-4 sm:p-5 flex items-center justify-between gap-2 group-hover:border-blue-300 transition-colors">
                  <div>
                    <div className="text-xs font-medium text-slate-500">{kpi.label}</div>
                    <div className="mt-1.5 text-2xl font-bold text-slate-900 tabular-nums">
                      {kpi.value}
                    </div>
                  </div>
                  <div className={`rounded-xl p-2.5 shrink-0 ${kpi.tone}`}>
                    <Icon className="h-5 w-5" />
                  </div>
                </Card>
              </Link>
            );
          })}
        </div>
      )}
    </div>
  );
}
