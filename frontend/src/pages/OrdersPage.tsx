import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus, Search } from 'lucide-react';
import { ApiError } from '../api/client';
import { buyersApi, banksApi, fetchAllPages, ordersApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { SearchableSelect } from '../components/SearchableSelect';
import { useToast } from '../components/ToastProvider';
import { PaginationBar } from '../components/PaginationBar';
import {
  Button,
  Card,
  FieldLabel,
  Input,
  Modal,
  PageHeader,
  Select,
  StatusBadge,
} from '../components/ui';
import { formatCurrency, formatDate, toDateInputValue } from '../lib/utils';
import type { ExportOrderDto, OrderStatus } from '../types/api';

const ORDER_FILTERS: Array<{ value: 'All' | OrderStatus; label: string }> = [
  { value: 'All', label: 'All' },
  { value: 'Pending', label: 'Pending' },
  { value: 'InProduction', label: 'In Production' },
  { value: 'Shipped', label: 'Shipped' },
  { value: 'Delivered', label: 'Delivered' },
];

export function OrdersPage() {
  const { user } = useAuth();
  const { notify } = useToast();
  const queryClient = useQueryClient();
  const canMutate = user?.role === 'Exporter' || user?.role === 'Admin';

  const [statusFilter, setStatusFilter] = useState<'All' | OrderStatus>('All');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<ExportOrderDto | null>(null);
  const [formError, setFormError] = useState<string | null>(null);

  const [orderNumber, setOrderNumber] = useState('');
  const [buyerId, setBuyerId] = useState('');
  const [advisingBankId, setAdvisingBankId] = useState('');
  const [issuingBankName, setIssuingBankName] = useState('');
  const [issuingSwiftBic, setIssuingSwiftBic] = useState('');
  const [description, setDescription] = useState('');
  const [quantity, setQuantity] = useState('');
  const [totalAmount, setTotalAmount] = useState('');
  const [orderDate, setOrderDate] = useState('');
  const [editStatus, setEditStatus] = useState<OrderStatus>('Pending');

  const { data: pagedOrders, isLoading } = useQuery({
    queryKey: ['orders', page, pageSize, search, statusFilter],
    queryFn: () => ordersApi.getAll(page, pageSize, search, statusFilter === 'All' ? undefined : statusFilter),
  });

  const { data: buyers = [] } = useQuery({
    queryKey: ['buyers', 'all'],
    queryFn: () => fetchAllPages(buyersApi.getAll),
    enabled: canMutate,
  });

  const { data: banks = [] } = useQuery({
    queryKey: ['banks', 'all'],
    queryFn: () => fetchAllPages(banksApi.getAll),
    enabled: canMutate,
  });

  const orders = pagedOrders?.items ?? [];

  const domesticBanks = banks.filter((b) => b.bank_type === 'AdvisingDomestic');

  const openCreate = () => {
    setEditing(null);
    setOrderNumber('');
    setBuyerId('');
    setAdvisingBankId('');
    setIssuingBankName('');
    setIssuingSwiftBic('');
    setDescription('');
    setQuantity('');
    setTotalAmount('');
    setOrderDate('');
    setEditStatus('Pending');
    setFormError(null);
    setModalOpen(true);
  };

  const openEdit = (order: ExportOrderDto) => {
    setEditing(order);
    setOrderNumber(order.order_number);
    setBuyerId(order.buyer_id);
    setDescription(order.product_description);
    setQuantity(String(order.quantity));
    setTotalAmount(String(order.total_amount));
    setOrderDate(toDateInputValue(order.order_date));
    setEditStatus(order.status);
    setFormError(null);
    setModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: () => {
      if (editing) {
        return ordersApi.update(editing.id, {
          product_description: description.trim(),
          quantity: Number(quantity),
          total_amount: Number(totalAmount),
          order_date: orderDate || null,
          status: editStatus,
          row_version: editing.row_version,
        });
      }
      return ordersApi.create({
        order_number: orderNumber.trim(),
        buyer_id: buyerId,
        advising_bank_id: advisingBankId || null,
        issuing_bank_name: issuingBankName.trim() || null,
        issuing_swift_bic: issuingSwiftBic.trim() || null,
        product_description: description.trim(),
        quantity: Number(quantity),
        total_amount: Number(totalAmount),
        order_date: orderDate || null,
      });
    },
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['orders'] });
      setModalOpen(false);
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'Failed to save order.');
    },
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    saveMutation.mutate();
  };

  const visible = orders;

  return (
    <div>
      <PageHeader
        title="Export Purchase Orders"
        subtitle={
          user?.role === 'Buyer'
            ? 'Purchase orders assigned to your buyer organization.'
            : 'Track garment purchase orders from booking through factory production and shipment.'
        }
        action={
          canMutate && (
            <Button onClick={openCreate}>
              <Plus className="h-4 w-4" />
              New Export Order
            </Button>
          )
        }
      />

      <Card>
        <div className="border-b border-slate-200 px-4 py-3 flex flex-wrap items-center justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2">
            {ORDER_FILTERS.map((f) => (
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
          <div className="relative w-full sm:w-64">
            <Search className="h-4 w-4 text-slate-400 absolute left-3 top-2.5" />
            <Input
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder="Search order #, buyer, goods..."
              className="pl-9"
            />
          </div>
        </div>

        <div className="md:hidden divide-y divide-slate-200">
          {isLoading ? (
            <div className="p-5 text-sm text-slate-500">Loading export orders...</div>
          ) : visible.length === 0 ? (
            <div className="p-5 text-sm text-slate-500">No export orders match this filter.</div>
          ) : (
            visible.map((o) => {
              const locked = o.status === 'Shipped' || o.status === 'Delivered';
              return (
                <div key={o.id} className="p-4 space-y-2.5">
                  <div className="flex items-center justify-between gap-2">
                    <span className="font-mono text-sm font-semibold text-slate-900">{o.order_number}</span>
                    <StatusBadge value={o.status} />
                  </div>
                  <div className="text-xs font-medium text-slate-700">{o.buyer_name}</div>
                  <div className="text-xs text-slate-500">{o.product_description}</div>
                  <div className="flex items-center justify-between text-xs pt-1">
                    <span className="text-slate-500">
                      {o.quantity.toLocaleString()} pcs · {formatDate(o.order_date)}
                    </span>
                    <span className="font-semibold text-slate-900 tabular-nums">
                      {formatCurrency(o.total_amount)}
                    </span>
                  </div>
                  {canMutate && (
                    <div className="flex justify-end pt-1">
                      <Button size="sm" variant="outline" disabled={locked} onClick={() => openEdit(o)}>
                        <Pencil className="h-3.5 w-3.5" />
                        Edit
                      </Button>
                    </div>
                  )}
                </div>
              );
            })
          )}
        </div>

        <div className="hidden md:block overflow-x-auto">
          <table className="w-full text-xs text-left">
            <thead className="bg-slate-50 text-[11px] font-medium text-slate-500 border-b border-slate-200">
              <tr>
                <th className="px-3 py-2.5 whitespace-nowrap">Order / Date</th>
                <th className="px-3 py-2.5">Buyer</th>
                <th className="px-3 py-2.5">Banks</th>
                <th className="px-3 py-2.5">Merchandise</th>
                <th className="px-3 py-2.5 text-right whitespace-nowrap">Value / Qty</th>
                <th className="px-3 py-2.5 text-center whitespace-nowrap">Status</th>
                {canMutate && <th className="px-3 py-2.5 text-right whitespace-nowrap">Action</th>}
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {isLoading ? (
                <tr>
                  <td colSpan={canMutate ? 7 : 6} className="px-3 py-6 text-slate-500">Loading export orders...</td>
                </tr>
              ) : visible.length === 0 ? (
                <tr>
                  <td colSpan={canMutate ? 7 : 6} className="px-3 py-6 text-slate-500">No export orders match this filter.</td>
                </tr>
              ) : (
                visible.map((o) => {
                  const locked = o.status === 'Shipped' || o.status === 'Delivered';
                  return (
                    <tr key={o.id} className="hover:bg-slate-50/70">
                      <td className="px-3 py-2.5 whitespace-nowrap">
                        <div className="font-mono font-medium text-slate-900">{o.order_number}</div>
                        <div className="text-[11px] text-slate-400">{formatDate(o.order_date)}</div>
                      </td>
                      <td className="px-3 py-2.5 text-slate-700 font-medium max-w-[140px] truncate" title={o.buyer_name}>{o.buyer_name}</td>
                      <td className="px-3 py-2.5 text-slate-600 max-w-[155px]">
                        <div className="font-medium text-slate-800 truncate" title={o.advising_bank_name || 'Unassigned'}>{o.advising_bank_name || 'Unassigned'}</div>
                        {o.issuing_bank_name && (
                          <div className="text-[11px] text-slate-400 truncate" title={o.issuing_bank_name}>LC: {o.issuing_bank_name}</div>
                        )}
                      </td>
                      <td className="px-3 py-2.5 text-slate-600 max-w-[160px] truncate" title={o.product_description}>{o.product_description}</td>
                      <td className="px-3 py-2.5 text-right tabular-nums whitespace-nowrap">
                        <div className="font-medium text-slate-900">{formatCurrency(o.total_amount)}</div>
                        <div className="text-[11px] text-slate-400">{o.quantity.toLocaleString()} pcs</div>
                      </td>
                      <td className="px-3 py-2.5 text-center whitespace-nowrap">
                        <StatusBadge value={o.status} />
                      </td>
                      {canMutate && (
                        <td className="px-3 py-2.5 text-right whitespace-nowrap">
                          <Button size="sm" variant="outline" disabled={locked} onClick={() => openEdit(o)}>
                            <Pencil className="h-3.5 w-3.5" />
                            Edit
                          </Button>
                        </td>
                      )}
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
        <PaginationBar
          page={pagedOrders?.page ?? page}
          pageSize={pagedOrders?.pageSize ?? pageSize}
          totalCount={pagedOrders?.totalCount ?? 0}
          totalPages={pagedOrders?.totalPages ?? 0}
          loading={isLoading}
          onPageChange={setPage}
        />
      </Card>

      <Modal
        open={modalOpen}
        title={editing ? `Edit Order — ${editing.order_number}` : 'Create Export Order'}
        onClose={() => setModalOpen(false)}
      >
        {formError && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {formError}
          </div>
        )}
        <form onSubmit={handleSubmit} className="space-y-3.5">
          <div>
            <FieldLabel label="Order Number" required />
            <Input
              required
              disabled={Boolean(editing)}
              value={orderNumber}
              onChange={(e) => setOrderNumber(e.target.value)}
              placeholder="EXP-2027-0201"
              className="font-mono"
            />
          </div>

          <div>
            <FieldLabel label="Buyer" required />
            <SearchableSelect
              required
              disabled={Boolean(editing)}
              value={buyerId}
              onChange={setBuyerId}
              placeholder="Search and select buyer..."
              searchPlaceholder="Search by name, email, country, or contact..."
              options={buyers.map((b) => ({
                value: b.id,
                label: b.name,
                subtitle: `${b.email}${b.contact_person ? ` · ${b.contact_person}` : ''}`,
                badge: b.country,
                searchText: `${b.name} ${b.email} ${b.country} ${b.contact_person ?? ''}`,
              }))}
            />
          </div>

          {!editing && (
            <>
              <div>
                <FieldLabel label="Advising Bank (Domestic)" required />
                <SearchableSelect
                  required
                  value={advisingBankId}
                  onChange={setAdvisingBankId}
                  placeholder="Search and select advising bank..."
                  searchPlaceholder="Search bank name or SWIFT BIC..."
                  options={domesticBanks.map((b) => ({
                    value: b.id,
                    label: b.name,
                    subtitle: `${b.country} · Domestic Advising`,
                    badge: b.swift_bic,
                    searchText: `${b.name} ${b.swift_bic} ${b.country}`,
                  }))}
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <FieldLabel label="Foreign Issuing Bank" />
                  <Input
                    value={issuingBankName}
                    onChange={(e) => setIssuingBankName(e.target.value)}
                    placeholder="Enter issuing bank name"
                  />
                </div>
                <div>
                  <FieldLabel label="Issuing SWIFT BIC" />
                  <Input
                    value={issuingSwiftBic}
                    onChange={(e) => setIssuingSwiftBic(e.target.value)}
                    placeholder="8 or 11 character BIC"
                    className="font-mono uppercase"
                  />
                </div>
              </div>
            </>
          )}

          <div>
            <FieldLabel label="Merchandise Description" required />
            <Input
              required
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Men's Cotton Knit Polo Shirts"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <FieldLabel label="Quantity (pcs)" required />
              <Input type="number" min={1} required value={quantity} onChange={(e) => setQuantity(e.target.value)} />
            </div>
            <div>
              <FieldLabel label="Total Amount (USD)" required />
              <Input type="number" min="0.01" step="0.01" required value={totalAmount} onChange={(e) => setTotalAmount(e.target.value)} />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <FieldLabel label="Order Date" />
              <Input type="date" value={orderDate} onChange={(e) => setOrderDate(e.target.value)} />
            </div>
            {editing && (
              <div>
                <FieldLabel label="Production Stage" />
                <Select value={editStatus} onChange={(e) => setEditStatus(e.target.value as OrderStatus)}>
                  {editing.status === 'Pending' && <option value="Pending">Pending</option>}
                  <option value="InProduction">In Production</option>
                </Select>
              </div>
            )}
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={saveMutation.isPending}>
              {saveMutation.isPending ? 'Saving...' : editing ? 'Save Changes' : 'Create Order'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
