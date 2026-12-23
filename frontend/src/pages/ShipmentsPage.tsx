import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { Anchor, ArrowRight, Plus, Search } from 'lucide-react';
import { ApiError } from '../api/client';
import { fetchAllPages, ordersApi, shipmentsApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ComplianceBar, RouteTrack } from '../components/RouteTrack';
import { PaginationBar } from '../components/PaginationBar';
import { SearchableSelect } from '../components/SearchableSelect';
import { useToast } from '../components/ToastProvider';
import {
  Button,
  Card,
  FieldLabel,
  Input,
  Modal,
  PageHeader,
  StatusBadge,
} from '../components/ui';
import { formatCurrency, formatDate } from '../lib/utils';
import type { ShipmentStatus } from '../types/api';

const FILTERS: Array<{ value: 'All' | ShipmentStatus; label: string }> = [
  { value: 'All', label: 'All' },
  { value: 'Created', label: 'Created' },
  { value: 'LoadingApproved', label: 'Loading Approved' },
  { value: 'Dispatched', label: 'Dispatched' },
  { value: 'Delivered', label: 'Delivered' },
];

const ORDER_STATUS_LABEL: Record<string, string> = {
  Pending: 'Pending',
  InProduction: 'In Production',
  Shipped: 'Shipped',
  Delivered: 'Delivered',
};

function isEtdOverdue(etd: string | null | undefined, status: ShipmentStatus): boolean {
  if (!etd || status === 'Delivered' || status === 'Dispatched') return false;
  const d = new Date(etd);
  if (Number.isNaN(d.getTime())) return false;
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return d < today;
}

export function ShipmentsPage() {
  const { user } = useAuth();
  const { notify } = useToast();
  const queryClient = useQueryClient();
  const canCreate = user?.role === 'Exporter' || user?.role === 'Admin';

  const [statusFilter, setStatusFilter] = useState<'All' | ShipmentStatus>('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [modalOpen, setModalOpen] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const [shipmentNumber, setShipmentNumber] = useState('');
  const [orderId, setOrderId] = useState('');
  const [blNumber, setBlNumber] = useState('');
  const [vessel, setVessel] = useState('');
  const [pol, setPol] = useState('');
  const [pod, setPod] = useState('');
  const [etd, setEtd] = useState('');

  const { data: pagedShipments, isLoading } = useQuery({
    queryKey: ['shipments', page, pageSize, search, statusFilter],
    queryFn: () => shipmentsApi.getAll(page, pageSize, search, statusFilter === 'All' ? undefined : statusFilter),
  });

  const { data: orders = [] } = useQuery({
    queryKey: ['orders', 'all'],
    queryFn: () => fetchAllPages(ordersApi.getAll),
    enabled: canCreate,
  });

  const shipments = pagedShipments?.items ?? [];

  const eligibleOrders = orders.filter((o) => o.status !== 'Delivered');

  const openCreate = () => {
    setShipmentNumber('');
    setOrderId('');
    setBlNumber('');
    setVessel('');
    setPol('');
    setPod('');
    setEtd('');
    setFormError(null);
    setModalOpen(true);
  };

  const createMutation = useMutation({
    mutationFn: () =>
      shipmentsApi.create({
        shipment_number: shipmentNumber.trim(),
        export_order_id: orderId,
        bl_number: blNumber.trim() || null,
        vessel: vessel.trim() || null,
        port_of_loading: pol.trim() || null,
        port_of_discharge: pod.trim() || null,
        etd: etd || null,
      }),
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['shipments'] });
      setModalOpen(false);
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'Failed to create shipment.');
    },
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    createMutation.mutate();
  };

  const visible = shipments;

  return (
    <div>
      <PageHeader
        title="Shipments"
        subtitle="Track export shipments and manage all 5 required compliance documents before departure."
        action={
          canCreate && (
            <Button onClick={openCreate}>
              <Plus className="h-4 w-4" />
              New Shipment
            </Button>
          )
        }
      />

      <Card className="mb-5">
        <div className="p-4 flex flex-wrap items-center justify-between gap-3">
          <div className="flex flex-wrap gap-2">
            {FILTERS.map((f) => (
              <button
                key={f.value}
                type="button"
                onClick={() => { setStatusFilter(f.value); setPage(1); }}
                className={`rounded-full px-3.5 py-1 text-xs font-medium cursor-pointer transition-colors ${
                  statusFilter === f.value
                    ? 'bg-[#0B2239] text-white'
                    : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
                }`}
              >
                {f.label}
              </button>
            ))}
          </div>

          <div className="relative w-full sm:w-72">
            <Search className="h-4 w-4 text-slate-400 absolute left-3 top-2.5" />
            <Input
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder="Search shipment #, order #, BL..."
              className="pl-9"
            />
          </div>
        </div>
      </Card>

      {isLoading ? (
        <Card className="p-6 text-sm text-slate-500">Loading shipments...</Card>
      ) : visible.length === 0 ? (
        <Card className="p-6 text-sm text-slate-500">No shipments match your filter.</Card>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
          {visible.map((s) => (
            <Card key={s.id} className="p-5 flex flex-col justify-between gap-4 hover:border-slate-300 transition-colors">
              <div className="space-y-3.5">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <Anchor className="h-4 w-4 text-[#2563EB]" />
                      <span className="font-mono text-base font-semibold text-slate-900">
                        {s.shipment_number}
                      </span>
                      <StatusBadge value={s.status} />
                      {isEtdOverdue(s.etd, s.status) && (
                        <StatusBadge value="Rejected" label="ETD Overdue" />
                      )}
                    </div>
                    <div className="mt-1 text-xs text-slate-500">
                      {s.buyer_name && (
                        <>
                          <strong className="text-slate-700">{s.buyer_name}</strong>
                          {s.buyer_country ? ` (${s.buyer_country})` : ''}
                          {' · '}
                        </>
                      )}
                      Order <span className="font-mono font-medium text-slate-700">{s.order_number}</span>
                      {' · '}BL <span className="font-mono text-slate-700">{s.bl_number || 'Pending'}</span>
                      {' · '}ETD <span className="tabular-nums text-slate-700">{formatDate(s.etd)}</span>
                    </div>
                    {s.product_description && (
                      <div className="mt-0.5 text-[11px] text-slate-500 truncate max-w-md">
                        Goods: {s.product_description}
                      </div>
                    )}
                  </div>
                </div>

                <RouteTrack
                  origin={s.port_of_loading}
                  destination={s.port_of_discharge}
                  vessel={s.vessel}
                  status={s.status}
                />

                <ComplianceBar checklist={s.checklist} />
              </div>

              <div className="flex items-center justify-end border-t border-slate-100 pt-3">
                <Link to={`/shipments/${s.id}`} className="w-full sm:w-auto">
                  <Button size="sm" variant="secondary" className="w-full sm:w-auto">
                    Open Workspace
                    <ArrowRight className="h-3.5 w-3.5" />
                  </Button>
                </Link>
              </div>
            </Card>
          ))}
        </div>
      )}

      {pagedShipments && pagedShipments.totalPages > 1 && (
        <Card className="mt-5">
          <PaginationBar
            page={pagedShipments.page}
            pageSize={pagedShipments.pageSize}
            totalCount={pagedShipments.totalCount}
            totalPages={pagedShipments.totalPages}
            loading={isLoading}
            onPageChange={setPage}
          />
        </Card>
      )}

      <Modal open={modalOpen} title="Create New Shipment" onClose={() => setModalOpen(false)}>
        {formError && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {formError}
          </div>
        )}
        <form onSubmit={handleSubmit} className="space-y-3.5">
          <div>
            <FieldLabel label="Shipment Number" required />
            <Input
              required
              value={shipmentNumber}
              onChange={(e) => setShipmentNumber(e.target.value)}
              placeholder="SHP-2027-0150"
              className="font-mono"
            />
          </div>
          <div>
            <FieldLabel label="Export Order" required />
            <SearchableSelect
              required
              value={orderId}
              onChange={setOrderId}
              placeholder="Search and select export order..."
              searchPlaceholder="Search by order #, buyer, or goods..."
              options={eligibleOrders.map((o) => ({
                value: o.id,
                label: `${o.order_number} — ${o.buyer_name}`,
                subtitle: `${o.product_description} · ${formatCurrency(o.total_amount)}`,
                badge: ORDER_STATUS_LABEL[o.status] ?? o.status,
              }))}
            />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <FieldLabel label="BL Number" />
              <Input value={blNumber} onChange={(e) => setBlNumber(e.target.value)} placeholder="e.g. BL-2027-0001" className="font-mono" />
            </div>
            <div>
              <FieldLabel label="Estimated Departure (ETD)" />
              <Input type="date" value={etd} onChange={(e) => setEtd(e.target.value)} />
            </div>
          </div>
          <div>
            <FieldLabel label="Vessel Name" />
            <Input value={vessel} onChange={(e) => setVessel(e.target.value)} placeholder="Enter vessel name" />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <FieldLabel label="Port of Loading" />
              <Input value={pol} onChange={(e) => setPol(e.target.value)} placeholder="Enter origin port" />
            </div>
            <div>
              <FieldLabel label="Port of Discharge" />
              <Input value={pod} onChange={(e) => setPod(e.target.value)} placeholder="Enter destination port" />
            </div>
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={createMutation.isPending}>
              {createMutation.isPending ? 'Creating...' : 'Create Shipment'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
