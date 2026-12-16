import { useState, type FormEvent } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import {
  Building2,
  Eye,
  EyeOff,
  KeyRound,
  Mail,
  Save,
  ShieldCheck,
  UserCheck,
} from 'lucide-react';
import { ApiError } from '../api/client';
import { usersApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { InitialsBadge } from '../components/BrandMark';
import { useToast } from '../components/ToastProvider';
import {
  Button,
  Card,
  FieldLabel,
  HashChip,
  Input,
  PageHeader,
  StatusBadge,
} from '../components/ui';

function passwordStrength(pw: string) {
  if (!pw) return { label: '', pct: 0, color: 'bg-slate-200' };
  let score = 0;
  if (pw.length >= 6) score++;
  if (pw.length >= 10) score++;
  if (/[A-Z]/.test(pw) && /[a-z]/.test(pw)) score++;
  if (/\d/.test(pw) && /[^A-Za-z0-9]/.test(pw)) score++;
  if (score <= 1) return { label: 'Weak', pct: 30, color: 'bg-red-500' };
  if (score <= 2) return { label: 'Fair', pct: 65, color: 'bg-amber-500' };
  return { label: 'Strong', pct: 100, color: 'bg-emerald-500' };
}

export function ProfilePage() {
  const { user, refreshMe } = useAuth();
  const { notify } = useToast();

  const { data: profile } = useQuery({
    queryKey: ['profile', user?.id],
    queryFn: () => usersApi.getProfile(user!.id),
    enabled: Boolean(user?.id),
  });

  const [draft, setDraft] = useState<{
    name: string;
    first_name: string;
    last_name: string;
    address: string;
  } | null>(null);

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showCurrent, setShowCurrent] = useState(false);
  const [showNew, setShowNew] = useState(false);

  const values = draft ?? {
    name: user?.name ?? '',
    first_name: profile?.first_name ?? '',
    last_name: profile?.last_name ?? '',
    address: profile?.address ?? '',
  };

  const updateField = (field: 'name' | 'first_name' | 'last_name' | 'address', value: string) => {
    setDraft({ ...values, [field]: value });
  };

  const updateMutation = useMutation({
    mutationFn: () =>
      usersApi.updateProfile(user!.id, {
        name: values.name.trim() || null,
        first_name: values.first_name.trim() || null,
        last_name: values.last_name.trim() || null,
        address: values.address.trim() || null,
      }),
    onSuccess: async (res) => {
      notify(res.message, 'success');
      setDraft(null);
      await refreshMe();
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to update profile.', 'error');
    },
  });

  const passwordMutation = useMutation({
    mutationFn: () =>
      usersApi.changePassword(user!.id, {
        current_password: currentPassword,
        new_password: newPassword,
      }),
    onSuccess: (res) => {
      notify(res.message, 'success');
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    },
    onError: (err) => {
      notify(err instanceof ApiError ? err.message : 'Failed to change password.', 'error');
    },
  });

  const handleProfileSubmit = (e: FormEvent) => {
    e.preventDefault();
    updateMutation.mutate();
  };

  const handlePasswordSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (newPassword.length < 6) {
      notify('New password must be at least 6 characters.', 'error');
      return;
    }
    if (newPassword !== confirmPassword) {
      notify('New password and confirmation do not match.', 'error');
      return;
    }
    passwordMutation.mutate();
  };

  if (!user) return null;

  const strength = passwordStrength(newPassword);
  const mismatch = Boolean(confirmPassword) && newPassword !== confirmPassword;

  return (
    <div className="space-y-6">
      <PageHeader
        title="Profile & Security"
        subtitle="Manage your personal information, workspace office address, and account password."
      />

      <Card className="p-5 sm:p-6 bg-gradient-to-r from-[#0B2239] via-[#123254] to-[#1A4570] text-white border-0 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div className="flex items-center gap-4">
            <InitialsBadge name={user.name} tone="navy" size="lg" />
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="text-lg font-bold tracking-tight text-white">{user.name}</h2>
                <StatusBadge value={user.role} />
              </div>
              <div className="mt-1 flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-slate-300">
                <span className="inline-flex items-center gap-1.5">
                  <Mail className="h-3.5 w-3.5 text-blue-300" />
                  {user.email}
                </span>
                {profile?.address && (
                  <span className="inline-flex items-center gap-1.5">
                    <Building2 className="h-3.5 w-3.5 text-emerald-300" />
                    {profile.address}
                  </span>
                )}
              </div>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <HashChip value={user.id} label="ID" />
          </div>
        </div>
      </Card>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
        <Card className="p-5 sm:p-6 lg:col-span-7">
          <div className="flex items-center gap-2.5 pb-4 mb-5 border-b border-slate-200">
            <div className="rounded-lg bg-blue-50 p-2 text-[#2563EB]">
              <UserCheck className="h-4 w-4" />
            </div>
            <div>
              <h3 className="text-sm font-semibold text-slate-900">Personal &amp; Office Details</h3>
              <p className="text-xs text-slate-500">
                Changes reflect across FABRIVA activity logs and greetings.
              </p>
            </div>
          </div>

          <form onSubmit={handleProfileSubmit} className="space-y-4">
            <div>
              <FieldLabel label="Display Name" required />
              <Input
                required
                minLength={2}
                value={values.name}
                onChange={(e) => updateField('name', e.target.value)}
                placeholder="Your display name"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <FieldLabel label="First Name" />
                <Input
                  value={values.first_name}
                  onChange={(e) => updateField('first_name', e.target.value)}
                  placeholder="First name"
                />
              </div>
              <div>
                <FieldLabel label="Last Name" />
                <Input
                  value={values.last_name}
                  onChange={(e) => updateField('last_name', e.target.value)}
                  placeholder="Last name"
                />
              </div>
            </div>

            <div>
              <FieldLabel label="Office / Company Address" />
              <Input
                value={values.address}
                onChange={(e) => updateField('address', e.target.value)}
                placeholder="City, Country or Industrial Zone"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-1">
              <div>
                <FieldLabel label="Work Email (Assigned)" />
                <Input value={user.email} disabled />
              </div>
              <div>
                <FieldLabel label="Workspace Role" />
                <Input value={user.role} disabled />
              </div>
            </div>

            <div className="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-slate-100">
              <span className="text-[11px] text-slate-400">
                Email and role changes are managed by Port Authority Admin.
              </span>
              <Button type="submit" disabled={updateMutation.isPending}>
                <Save className="h-4 w-4" />
                {updateMutation.isPending ? 'Saving...' : 'Save Profile'}
              </Button>
            </div>
          </form>
        </Card>

        <Card className="p-5 sm:p-6 lg:col-span-5">
          <div className="flex items-center gap-2.5 pb-4 mb-5 border-b border-slate-200">
            <div className="rounded-lg bg-emerald-50 p-2 text-emerald-700">
              <KeyRound className="h-4 w-4" />
            </div>
            <div>
              <h3 className="text-sm font-semibold text-slate-900">Security &amp; Password</h3>
              <p className="text-xs text-slate-500">Update your sign-in password anytime.</p>
            </div>
          </div>

          <form onSubmit={handlePasswordSubmit} className="space-y-4">
            <div>
              <FieldLabel label="Current Password" required />
              <div className="relative">
                <Input
                  type={showCurrent ? 'text' : 'password'}
                  required
                  value={currentPassword}
                  onChange={(e) => setCurrentPassword(e.target.value)}
                  placeholder="Enter current password"
                  className="pr-10"
                />
                <button
                  type="button"
                  onClick={() => setShowCurrent((v) => !v)}
                  aria-label={showCurrent ? 'Hide current password' : 'Show current password'}
                  className="absolute right-2.5 top-2.5 text-slate-400 hover:text-slate-600 cursor-pointer"
                >
                  {showCurrent ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              </div>
            </div>

            <div>
              <FieldLabel label="New Password" required />
              <div className="relative">
                <Input
                  type={showNew ? 'text' : 'password'}
                  required
                  minLength={6}
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  placeholder="Minimum 6 characters"
                  className="pr-10"
                />
                <button
                  type="button"
                  onClick={() => setShowNew((v) => !v)}
                  aria-label={showNew ? 'Hide new password' : 'Show new password'}
                  className="absolute right-2.5 top-2.5 text-slate-400 hover:text-slate-600 cursor-pointer"
                >
                  {showNew ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              </div>
              {newPassword && (
                <div className="mt-2 space-y-1">
                  <div className="flex justify-between text-[11px] text-slate-500">
                    <span>Password strength</span>
                    <span className="font-semibold text-slate-700">{strength.label}</span>
                  </div>
                  <div className="h-1.5 rounded-full bg-slate-100 overflow-hidden">
                    <div
                      className={`h-full rounded-full transition-all duration-200 ${strength.color}`}
                      style={{ width: `${strength.pct}%` }}
                    />
                  </div>
                </div>
              )}
            </div>

            <div>
              <FieldLabel label="Confirm New Password" required />
              <Input
                type={showNew ? 'text' : 'password'}
                required
                minLength={6}
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
                placeholder="Re-enter new password"
              />
              {mismatch && (
                <p className="mt-1 text-xs text-red-600">Passwords do not match.</p>
              )}
            </div>

            <div className="pt-2">
              <Button
                type="submit"
                variant="secondary"
                disabled={passwordMutation.isPending || mismatch}
                className="w-full"
              >
                <ShieldCheck className="h-4 w-4" />
                {passwordMutation.isPending ? 'Updating Password...' : 'Update Password'}
              </Button>
            </div>
          </form>
        </Card>
      </div>
    </div>
  );
}
