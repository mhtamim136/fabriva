import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { UserPlus } from 'lucide-react';
import { ApiError } from '../api/client';
import { authApi, usersApi } from '../api/endpoints';
import { InitialsBadge } from '../components/BrandMark';
import { PaginationBar } from '../components/PaginationBar';
import { useToast } from '../components/ToastProvider';
import {
  Button,
  Card,
  FieldLabel,
  HashChip,
  Input,
  Modal,
  PageHeader,
  Select,
  StatusBadge,
} from '../components/ui';
import type { UserRole } from '../types/api';

const ROLES: UserRole[] = ['Exporter', 'Buyer', 'Bank', 'Admin'];

export function UsersAdminPage() {
  const { notify } = useToast();
  const queryClient = useQueryClient();

  const [modalOpen, setModalOpen] = useState(false);
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [formError, setFormError] = useState<string | null>(null);
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<UserRole>('Exporter');

  const { data: pagedUsers, isLoading } = useQuery({
    queryKey: ['users', page, pageSize],
    queryFn: () => usersApi.getAll(page, pageSize),
  });
  const users = pagedUsers?.items ?? [];

  const registerMutation = useMutation({
    mutationFn: () =>
      authApi.register({
        name: name.trim(),
        email: email.trim(),
        password,
        role,
      }),
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['users'] });
      setModalOpen(false);
      setName('');
      setEmail('');
      setPassword('');
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'Failed to register user.');
    },
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    registerMutation.mutate();
  };

  return (
    <div>
      <PageHeader
        title="Team & Partner Directory"
        subtitle="Manage onboarded exporter, bank, buyer, and port authority accounts."
        action={
          <Button onClick={() => { setFormError(null); setModalOpen(true); }}>
            <UserPlus className="h-4 w-4" />
            Invite Member
          </Button>
        }
      />

      <Card>
        <div className="md:hidden divide-y divide-slate-200">
          {isLoading ? (
            <div className="p-5 text-sm text-slate-500">Loading directory...</div>
          ) : (
            users.map((u) => (
              <div key={u.id} className="p-4 space-y-2">
                <div className="flex items-center justify-between gap-2">
                  <div className="flex items-center gap-2.5 min-w-0">
                    <InitialsBadge name={u.name} />
                    <div className="min-w-0">
                      <div className="font-medium text-sm text-slate-900 truncate">{u.name}</div>
                      <div className="text-xs text-slate-500 truncate">{u.email}</div>
                    </div>
                  </div>
                  <StatusBadge value={u.role} />
                </div>
                {u.UserProfile?.address && (
                  <div className="text-xs text-slate-500">{u.UserProfile.address}</div>
                )}
              </div>
            ))
          )}
        </div>

        <div className="hidden md:block overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-200">
              <tr>
                <th className="px-4 py-3">Member</th>
                <th className="px-4 py-3">Email</th>
                <th className="px-4 py-3 text-center">Role</th>
                <th className="px-4 py-3">Office / Address</th>
                <th className="px-4 py-3">Account ID</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {isLoading ? (
                <tr>
                  <td colSpan={5} className="px-4 py-6 text-slate-500">Loading directory...</td>
                </tr>
              ) : (
                users.map((u) => (
                  <tr key={u.id} className="hover:bg-slate-50/70">
                    <td className="px-4 py-3">
                      <div className="flex items-center gap-2.5">
                        <InitialsBadge name={u.name} />
                        <span className="font-medium text-slate-900">{u.name}</span>
                      </div>
                    </td>
                    <td className="px-4 py-3 text-slate-600">{u.email}</td>
                    <td className="px-4 py-3 text-center">
                      <StatusBadge value={u.role} />
                    </td>
                    <td className="px-4 py-3 text-slate-500 text-xs">
                      {u.UserProfile?.address || '—'}
                    </td>
                    <td className="px-4 py-3">
                      <HashChip value={u.id} />
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
        <PaginationBar
          page={pagedUsers?.page ?? page}
          pageSize={pagedUsers?.pageSize ?? pageSize}
          totalCount={pagedUsers?.totalCount ?? 0}
          totalPages={pagedUsers?.totalPages ?? 0}
          onPageChange={setPage}
        />
      </Card>

      <Modal open={modalOpen} title="Add Workspace Account" onClose={() => setModalOpen(false)}>
        {formError && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {formError}
          </div>
        )}
        <form onSubmit={handleSubmit} className="space-y-3.5">
          <div>
            <FieldLabel label="Full Name" required />
            <Input required value={name} onChange={(e) => setName(e.target.value)} placeholder="Trade Operations Lead" />
          </div>
          <div>
            <FieldLabel label="Work Email" required />
            <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} placeholder="user@company.com" />
          </div>
          <div>
            <FieldLabel label="Password" required />
            <Input type="password" required minLength={6} value={password} onChange={(e) => setPassword(e.target.value)} placeholder="Minimum 6 characters" />
          </div>
          <div>
            <FieldLabel label="Workspace Role" required />
            <Select value={role} onChange={(e) => setRole(e.target.value as UserRole)}>
              {ROLES.map((r) => (
                <option key={r} value={r}>{r}</option>
              ))}
            </Select>
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={registerMutation.isPending}>
              {registerMutation.isPending ? 'Creating...' : 'Create Account'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
