import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus, Search } from 'lucide-react';
import { ApiError } from '../api/client';
import { buyersApi, fetchAllPages, usersApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { InitialsBadge } from '../components/BrandMark';
import { PaginationBar } from '../components/PaginationBar';
import { SearchableSelect } from '../components/SearchableSelect';
import { useToast } from '../components/ToastProvider';
import { Button, Card, FieldLabel, Input, Modal, PageHeader, StatusBadge } from '../components/ui';
import type { BuyerDto } from '../types/api';

export function BuyersPage() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'Admin';
  const { notify } = useToast();
  const queryClient = useQueryClient();
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<BuyerDto | null>(null);
  const [formError, setFormError] = useState<string | null>(null);

  const [name, setName] = useState('');
  const [country, setCountry] = useState('');
  const [email, setEmail] = useState('');
  const [contactPerson, setContactPerson] = useState('');
  const [userId, setUserId] = useState('');
  const [exporterUserId, setExporterUserId] = useState('');

  const { data: pagedBuyers, isLoading } = useQuery({
    queryKey: ['buyers', page, pageSize, search],
    queryFn: () => buyersApi.getAll(page, pageSize, search),
  });
  const { data: allUsers = [] } = useQuery({
    queryKey: ['users', 'all-for-buyers'],
    queryFn: () => fetchAllPages(usersApi.getAll),
    enabled: isAdmin,
  });
  const exporters = allUsers.filter((u) => u.role === 'Exporter');
  const buyerUsers = allUsers.filter((u) => u.role === 'Buyer');
  const buyers = pagedBuyers?.items ?? [];

  const openCreate = () => {
    setEditing(null);
    setName('');
    setCountry('');
    setEmail('');
    setContactPerson('');
    setUserId('');
    setExporterUserId('');
    setFormError(null);
    setModalOpen(true);
  };

  const openEdit = (buyer: BuyerDto) => {
    setEditing(buyer);
    setName(buyer.name);
    setCountry(buyer.country);
    setEmail(buyer.email);
    setContactPerson(buyer.contact_person ?? '');
    setUserId(buyer.user_id ?? '');
    setExporterUserId(buyer.exporter_user_id ?? '');
    setFormError(null);
    setModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: () => {
      const payload = {
        name: name.trim(),
        country: country.trim(),
        email: email.trim(),
        contact_person: contactPerson.trim() || null,
        user_id: isAdmin ? (userId.trim() || null) : (editing?.user_id ?? null),
        ...(isAdmin ? { exporter_user_id: exporterUserId || null } : {}),
      };
      return editing
        ? buyersApi.update(editing.id, { ...payload, row_version: editing.row_version })
        : buyersApi.create(payload);
    },
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['buyers'] });
      setModalOpen(false);
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'Failed to save buyer.');
    },
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    saveMutation.mutate();
  };

  const filtered = buyers;

  return (
    <div>
      <PageHeader
        title="International Buyers"
        subtitle="Manage importing companies and their linked buyer portal accounts."
        action={
          <Button onClick={openCreate}>
            <Plus className="h-4 w-4" />
            New Buyer
          </Button>
        }
      />

      <Card>
        <div className="border-b border-slate-200 px-4 py-3 flex items-center gap-3">
          <div className="relative flex-1 max-w-sm">
            <Search className="h-4 w-4 text-slate-400 absolute left-3 top-2.5" />
            <Input
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder="Search buyer name, country, or email..."
              className="pl-9"
            />
          </div>
          <span className="text-xs text-slate-500 ml-auto tabular-nums">
            {isLoading ? 'Loading...' : `${pagedBuyers?.totalCount ?? filtered.length} buyers`}
          </span>
        </div>

        <div className="md:hidden divide-y divide-slate-200">
          {isLoading ? (
            <div className="p-5 text-sm text-slate-500">Loading buyers...</div>
          ) : filtered.length === 0 ? (
            <div className="p-5 text-sm text-slate-500">No buyers found.</div>
          ) : (
            filtered.map((b) => (
              <div key={b.id} className="p-4 space-y-2.5">
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-center gap-2.5 min-w-0">
                    <InitialsBadge name={b.name} tone="emerald" />
                    <div className="min-w-0">
                      <div className="font-medium text-sm text-slate-900 truncate">{b.name}</div>
                      <div className="text-xs text-slate-500">{b.country}</div>
                    </div>
                  </div>
                  {b.user_id ? <StatusBadge value="Buyer" /> : <span className="text-xs text-slate-400">Unlinked</span>}
                </div>
                <div className="text-xs text-slate-600 space-y-0.5">
                  <div>{b.email}</div>
                  {b.contact_person && <div className="text-slate-500">Contact: {b.contact_person}</div>}
                </div>
                <div className="flex justify-end">
                  <Button size="sm" variant="outline" onClick={() => openEdit(b)}>
                    <Pencil className="h-3.5 w-3.5" />
                    Edit
                  </Button>
                </div>
              </div>
            ))
          )}
        </div>

        <div className="hidden md:block overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-200">
              <tr>
                <th className="px-4 py-3">Buyer</th>
                <th className="px-4 py-3">Country</th>
                <th className="px-4 py-3">Email</th>
                <th className="px-4 py-3">Contact Person</th>
                <th className="px-4 py-3 text-center">Portal Access</th>
                <th className="px-4 py-3 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {isLoading ? (
                <tr>
                  <td colSpan={6} className="px-4 py-6 text-slate-500">Loading buyers...</td>
                </tr>
              ) : filtered.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-4 py-6 text-slate-500">No buyers found.</td>
                </tr>
              ) : (
                filtered.map((b) => (
                  <tr key={b.id} className="hover:bg-slate-50/70">
                    <td className="px-4 py-3">
                      <div className="flex items-center gap-2.5">
                        <InitialsBadge name={b.name} tone="emerald" />
                        <span className="font-medium text-slate-900">{b.name}</span>
                      </div>
                    </td>
                    <td className="px-4 py-3 text-slate-600">{b.country}</td>
                    <td className="px-4 py-3 text-slate-600">{b.email}</td>
                    <td className="px-4 py-3 text-slate-600">{b.contact_person || '—'}</td>
                    <td className="px-4 py-3 text-center">
                      {b.user_id ? <StatusBadge value="Buyer" /> : <span className="text-xs text-slate-400">Unlinked</span>}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Button size="sm" variant="outline" onClick={() => openEdit(b)}>
                        <Pencil className="h-3.5 w-3.5" />
                        Edit
                      </Button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
        <PaginationBar
          page={pagedBuyers?.page ?? page}
          pageSize={pagedBuyers?.pageSize ?? pageSize}
          totalCount={pagedBuyers?.totalCount ?? 0}
          totalPages={pagedBuyers?.totalPages ?? 0}
          loading={isLoading}
          onPageChange={setPage}
        />
      </Card>

      <Modal
        open={modalOpen}
        title={editing ? `Edit Buyer — ${editing.name}` : 'Create New Buyer'}
        onClose={() => setModalOpen(false)}
      >
        {formError && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {formError}
          </div>
        )}
        <form onSubmit={handleSubmit} className="space-y-3.5">
          <div>
            <FieldLabel label="Company Name" required />
            <Input required value={name} onChange={(e) => setName(e.target.value)} placeholder="Enter company name" />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div>
              <FieldLabel label="Country" required />
              <Input required value={country} onChange={(e) => setCountry(e.target.value)} placeholder="Enter country" />
            </div>
            <div>
              <FieldLabel label="Contact Person" />
              <Input value={contactPerson} onChange={(e) => setContactPerson(e.target.value)} placeholder="Enter contact name" />
            </div>
          </div>
          <div>
            <FieldLabel label="Contact Email" required />
            <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} placeholder="orders@buyer.com" />
          </div>
          {isAdmin && (
            <>
              <div>
                <FieldLabel label="Owning Exporter" required={!editing} />
                <SearchableSelect
                  required={!editing}
                  value={exporterUserId}
                  onChange={setExporterUserId}
                  placeholder="Search and select exporter..."
                  searchPlaceholder="Search exporter by name or email..."
                  options={exporters.map((ex) => ({
                    value: ex.id,
                    label: ex.name,
                    subtitle: ex.email,
                    badge: 'Exporter',
                  }))}
                />
              </div>
              <div>
                <FieldLabel label="Linked Buyer Portal Account (Optional)" />
                <SearchableSelect
                  value={userId}
                  onChange={setUserId}
                  placeholder="No linked portal login (click to choose)"
                  searchPlaceholder="Search buyer user by name or email..."
                  options={buyerUsers.map((bu) => ({
                    value: bu.id,
                    label: bu.name,
                    subtitle: bu.email,
                    badge: 'Buyer',
                  }))}
                />
              </div>
            </>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={saveMutation.isPending}>
              {saveMutation.isPending ? 'Saving...' : editing ? 'Save Changes' : 'Create Buyer'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
