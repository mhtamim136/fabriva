import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { KeyRound, Search, ShieldOff, ShieldCheck, UserCog, UserPlus } from 'lucide-react';
import { ApiError } from '../api/client';
import { authApi, usersApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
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
import type { UserDto, UserRole } from '../types/api';

const ROLES: UserRole[] = ['Exporter', 'Buyer', 'Bank', 'Admin'];

export function UsersAdminPage() {
  const { user: currentUser } = useAuth();
  const { notify } = useToast();
  const queryClient = useQueryClient();

  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [inviteOpen, setInviteOpen] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<UserRole>('Exporter');
  const [officeAddress, setOfficeAddress] = useState('');

  const [roleTarget, setRoleTarget] = useState<UserDto | null>(null);
  const [newRole, setNewRole] = useState<UserRole>('Exporter');

  const [resetTarget, setResetTarget] = useState<UserDto | null>(null);
  const [resetPasswordValue, setResetPasswordValue] = useState('');

  const { data: pagedUsers, isLoading } = useQuery({
    queryKey: ['users', page, pageSize, search],
    queryFn: () => usersApi.getAll(page, pageSize, search),
  });
  const users = pagedUsers?.items ?? [];

  const openInvite = () => {
    setFormError(null);
    setName('');
    setEmail('');
    setPassword('');
    setRole('Exporter');
    setOfficeAddress('');
    setInviteOpen(true);
  };

  const registerMutation = useMutation({
    mutationFn: () =>
      authApi.register({
        name: name.trim(),
        email: email.trim(),
        password,
        role,
        office_address: officeAddress.trim() || null,
      }),
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['users'] });
      setInviteOpen(false);
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'Failed to register user.');
    },
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      usersApi.updateStatus(id, isActive),
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to update account status.', 'error');
    },
  });

  const roleMutation = useMutation({
    mutationFn: ({ id, targetRole }: { id: string; targetRole: UserRole }) =>
      usersApi.updateRole(id, targetRole),
    onSuccess: (res) => {
      notify(res.message, 'success');
      void queryClient.invalidateQueries({ queryKey: ['users'] });
      setRoleTarget(null);
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to update role.', 'error');
    },
  });

  const resetPwMutation = useMutation({
    mutationFn: ({ id, newPw }: { id: string; newPw: string }) =>
      usersApi.resetPassword(id, newPw),
    onSuccess: (res) => {
      notify(res.message, 'success');
      setResetTarget(null);
      setResetPasswordValue('');
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to reset password.', 'error');
    },
  });

  const handleInviteSubmit = (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    if (password.length < 8) {
      setFormError('Password must be at least 8 characters.');
      return;
    }
    registerMutation.mutate();
  };

  return (
    <div>
      <PageHeader
        title="Team & Partner Directory"
        subtitle="Manage onboarded exporter, bank, buyer, and administrator accounts."
        action={
          <Button onClick={openInvite}>
            <UserPlus className="h-4 w-4" />
            Invite Member
          </Button>
        }
      />

      <Card>
        <div className="border-b border-slate-200 px-4 py-3 flex flex-wrap items-center gap-3">
          <div className="relative flex-1 min-w-[200px] max-w-sm">
            <Search className="h-4 w-4 text-slate-400 absolute left-3 top-2.5" />
            <Input
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder="Search name, email, or office..."
              className="pl-9"
            />
          </div>
          <span className="text-xs text-slate-500 ml-auto tabular-nums">
            {isLoading ? 'Loading...' : `${pagedUsers?.totalCount ?? users.length} accounts`}
          </span>
        </div>

        <div className="md:hidden divide-y divide-slate-200">
          {isLoading ? (
            <div className="p-5 text-sm text-slate-500">Loading directory...</div>
          ) : users.length === 0 ? (
            <div className="p-5 text-sm text-slate-500">No matching accounts found.</div>
          ) : (
            users.map((u) => {
              const active = u.is_active !== false;
              const isSelf = u.id === currentUser?.id;
              return (
                <div key={u.id} className="p-4 space-y-2.5">
                  <div className="flex items-start justify-between gap-2">
                    <div className="flex items-center gap-2.5 min-w-0">
                      <InitialsBadge name={u.name} />
                      <div className="min-w-0">
                        <div className="font-medium text-sm text-slate-900 truncate">{u.name}</div>
                        <div className="text-xs text-slate-500 truncate">{u.email}</div>
                      </div>
                    </div>
                    <div className="flex flex-col items-end gap-1 shrink-0">
                      <StatusBadge value={u.role} />
                      <StatusBadge value={active ? 'Active' : 'Rejected'} label={active ? 'Active' : 'Deactivated'} />
                    </div>
                  </div>
                  {u.UserProfile?.address && (
                    <div className="text-xs text-slate-500">{u.UserProfile.address}</div>
                  )}
                  <div className="flex flex-wrap gap-1.5 pt-1">
                    <Button
                      size="sm"
                      variant="outline"
                      disabled={isSelf}
                      onClick={() => { setRoleTarget(u); setNewRole(u.role); }}
                    >
                      <UserCog className="h-3.5 w-3.5" />
                      Role
                    </Button>
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => { setResetTarget(u); setResetPasswordValue(''); }}
                    >
                      <KeyRound className="h-3.5 w-3.5" />
                      Reset PW
                    </Button>
                    <Button
                      size="sm"
                      variant={active ? 'danger' : 'success'}
                      disabled={isSelf || statusMutation.isPending}
                      onClick={() => statusMutation.mutate({ id: u.id, isActive: !active })}
                    >
                      {active ? <ShieldOff className="h-3.5 w-3.5" /> : <ShieldCheck className="h-3.5 w-3.5" />}
                      {active ? 'Deactivate' : 'Reactivate'}
                    </Button>
                  </div>
                </div>
              );
            })
          )}
        </div>

        <div className="hidden md:block overflow-x-auto">
          <table className="w-full text-xs text-left">
            <thead className="bg-slate-50 text-[11px] font-medium text-slate-500 border-b border-slate-200">
              <tr>
                <th className="px-3 py-2.5">Member</th>
                <th className="px-3 py-2.5">Email</th>
                <th className="px-3 py-2.5 text-center whitespace-nowrap">Role</th>
                <th className="px-3 py-2.5 text-center whitespace-nowrap">Status</th>
                <th className="px-3 py-2.5">Office</th>
                <th className="px-3 py-2.5 whitespace-nowrap">ID</th>
                <th className="px-3 py-2.5 text-right whitespace-nowrap">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {isLoading ? (
                <tr>
                  <td colSpan={7} className="px-3 py-6 text-slate-500">Loading directory...</td>
                </tr>
              ) : users.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-3 py-6 text-slate-500">No matching accounts found.</td>
                </tr>
              ) : (
                users.map((u) => {
                  const active = u.is_active !== false;
                  const isSelf = u.id === currentUser?.id;
                  return (
                    <tr key={u.id} className="hover:bg-slate-50/70">
                      <td className="px-3 py-2.5">
                        <div className="flex items-center gap-2">
                          <InitialsBadge name={u.name} />
                          <span className="font-medium text-slate-900 truncate max-w-[140px]" title={u.name}>{u.name}</span>
                        </div>
                      </td>
                      <td className="px-3 py-2.5 text-slate-600 max-w-[180px] truncate" title={u.email}>{u.email}</td>
                      <td className="px-3 py-2.5 text-center whitespace-nowrap">
                        <StatusBadge value={u.role} />
                      </td>
                      <td className="px-3 py-2.5 text-center whitespace-nowrap">
                        <StatusBadge value={active ? 'Active' : 'Rejected'} label={active ? 'Active' : 'Deactivated'} />
                      </td>
                      <td className="px-3 py-2.5 text-slate-500 max-w-[160px] truncate" title={u.UserProfile?.address ?? ''}>
                        {u.UserProfile?.address || 'Not set'}
                      </td>
                      <td className="px-3 py-2.5 whitespace-nowrap">
                        <HashChip value={u.id} />
                      </td>
                      <td className="px-3 py-2.5 text-right whitespace-nowrap">
                        <div className="inline-flex items-center gap-1.5">
                          <Button
                            size="sm"
                            variant="outline"
                            disabled={isSelf}
                            title={isSelf ? 'Cannot change your own role' : 'Change role'}
                            onClick={() => { setRoleTarget(u); setNewRole(u.role); }}
                          >
                            Role
                          </Button>
                          <Button
                            size="sm"
                            variant="outline"
                            title="Reset user password"
                            onClick={() => { setResetTarget(u); setResetPasswordValue(''); }}
                          >
                            Password
                          </Button>
                          <Button
                            size="sm"
                            variant={active ? 'danger' : 'success'}
                            disabled={isSelf || statusMutation.isPending}
                            title={isSelf ? 'Cannot deactivate your own account' : active ? 'Deactivate account' : 'Reactivate account'}
                            onClick={() => statusMutation.mutate({ id: u.id, isActive: !active })}
                          >
                            {active ? 'Deactivate' : 'Reactivate'}
                          </Button>
                        </div>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
        <PaginationBar
          page={pagedUsers?.page ?? page}
          pageSize={pagedUsers?.pageSize ?? pageSize}
          totalCount={pagedUsers?.totalCount ?? 0}
          totalPages={pagedUsers?.totalPages ?? 0}
          loading={isLoading}
          onPageChange={setPage}
        />
      </Card>

      <Modal open={inviteOpen} title="Add Workspace Account" onClose={() => setInviteOpen(false)}>
        {formError && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {formError}
          </div>
        )}
        <form onSubmit={handleInviteSubmit} autoComplete="off" className="space-y-3.5">
          <div>
            <FieldLabel label="Full Name" required />
            <Input
              required
              autoComplete="off"
              name="invite_full_name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Enter full name"
            />
          </div>
          <div>
            <FieldLabel label="Work Email" required />
            <Input
              type="email"
              required
              autoComplete="off"
              name="invite_work_email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="Enter work email"
            />
          </div>
          <div>
            <FieldLabel label="Temporary Password" required />
            <Input
              type="password"
              required
              minLength={8}
              autoComplete="new-password"
              name="invite_new_password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Minimum 8 characters"
            />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <FieldLabel label="Workspace Role" required />
              <Select value={role} onChange={(e) => setRole(e.target.value as UserRole)}>
                {ROLES.map((r) => (
                  <option key={r} value={r}>{r}</option>
                ))}
              </Select>
            </div>
            <div>
              <FieldLabel label="Office / Location" />
              <Input
                autoComplete="off"
                value={officeAddress}
                onChange={(e) => setOfficeAddress(e.target.value)}
                placeholder="City, Country (optional)"
              />
            </div>
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setInviteOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={registerMutation.isPending}>
              {registerMutation.isPending ? 'Creating...' : 'Create Account'}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(roleTarget)} title={`Change Role — ${roleTarget?.name ?? ''}`} onClose={() => setRoleTarget(null)}>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (roleTarget) roleMutation.mutate({ id: roleTarget.id, targetRole: newRole });
          }}
          className="space-y-4"
        >
          <div>
            <FieldLabel label="Assigned Role" required />
            <Select value={newRole} onChange={(e) => setNewRole(e.target.value as UserRole)}>
              {ROLES.map((r) => (
                <option key={r} value={r}>{r}</option>
              ))}
            </Select>
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setRoleTarget(null)}>Cancel</Button>
            <Button type="submit" disabled={roleMutation.isPending}>
              {roleMutation.isPending ? 'Updating...' : 'Save Role'}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(resetTarget)} title={`Reset Password — ${resetTarget?.name ?? ''}`} onClose={() => setResetTarget(null)}>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (resetTarget) resetPwMutation.mutate({ id: resetTarget.id, newPw: resetPasswordValue });
          }}
          autoComplete="off"
          className="space-y-4"
        >
          <p className="text-xs text-slate-600">
            Sets a new password and clears any temporary login lockout for <strong>{resetTarget?.email}</strong>.
          </p>
          <div>
            <FieldLabel label="New Password" required />
            <Input
              type="password"
              required
              minLength={8}
              autoComplete="new-password"
              value={resetPasswordValue}
              onChange={(e) => setResetPasswordValue(e.target.value)}
              placeholder="Minimum 8 characters"
            />
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setResetTarget(null)}>Cancel</Button>
            <Button type="submit" disabled={resetPwMutation.isPending || resetPasswordValue.length < 8}>
              {resetPwMutation.isPending ? 'Resetting...' : 'Reset Password'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
