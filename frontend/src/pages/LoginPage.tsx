import { useState, type FormEvent } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import {
  Anchor,
  Building2,
  CheckCircle2,
  Eye,
  EyeOff,
  FileCheck2,
  Globe2,
  KeyRound,
  Landmark,
  Lock,
  ShieldCheck,
  Ship,
} from 'lucide-react';
import { ApiError } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { BrandLogo } from '../components/BrandMark';
import { Button, Card, FieldLabel, Input, Modal } from '../components/ui';

const SAVED_EMAIL_KEY = 'fabriva_saved_email';

const WORKFLOW_STEPS = [
  { title: 'Exporter', desc: 'Books orders & uploads trade PDFs', icon: Ship },
  { title: 'Trade Bank', desc: 'Anchors LC; approves CI & PL', icon: Landmark },
  { title: 'Port Authority', desc: 'Clears loading, B/L & origin', icon: Building2 },
  { title: 'Global Buyer', desc: 'Verifies copy, waives & confirms', icon: FileCheck2 },
];

const REQUIRED_DOCS = [
  'Letter of Credit',
  'Commercial Invoice',
  'Packing List',
  'Bill of Lading',
  'Cert. of Origin',
];

export function LoginPage() {
  const { user, loading, sessionMessage, clearSessionMessage, login, recoverTwoFactor } = useAuth();
  const navigate = useNavigate();

  const [savedEmail] = useState(() => localStorage.getItem(SAVED_EMAIL_KEY) ?? '');
  const [email, setEmail] = useState(savedEmail);
  const [password, setPassword] = useState('');
  const [rememberMe, setRememberMe] = useState(Boolean(savedEmail));
  const [showPass, setShowPass] = useState(false);
  const [needsTotp, setNeedsTotp] = useState(false);
  const [useRecovery, setUseRecovery] = useState(false);
  const [totpCode, setTotpCode] = useState('');
  const [recoveryCode, setRecoveryCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [forgotOpen, setForgotOpen] = useState(false);

  if (!loading && user) {
    return <Navigate to="/dashboard" replace />;
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      const cleanEmail = email.trim();
      if (needsTotp && useRecovery) {
        await recoverTwoFactor(cleanEmail, password, recoveryCode);
      } else {
        await login(cleanEmail, password, needsTotp ? totpCode : undefined);
      }
      if (rememberMe) {
        localStorage.setItem(SAVED_EMAIL_KEY, cleanEmail);
      } else {
        localStorage.removeItem(SAVED_EMAIL_KEY);
      }
      navigate('/dashboard');
    } catch (err) {
      if (err instanceof ApiError) {
        const data = err.data as { requires_two_factor?: boolean } | null;
        if (data?.requires_two_factor) {
          setNeedsTotp(true);
          setError('Enter the 6-digit code from your authenticator app.');
        } else {
          setError(err.message);
        }
      } else {
        setError('Unable to sign in.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen grid lg:grid-cols-12 bg-[#F4F6FA]">
      <div className="hidden lg:flex lg:col-span-6 flex-col justify-between bg-[#0B2239] bg-gradient-to-br from-[#071523] via-[#0E2945] to-[#16426A] text-white p-12 relative overflow-hidden">
        <div className="maritime-grid pointer-events-none absolute inset-0" />
        <div className="pointer-events-none absolute -top-24 -right-24 h-80 w-80 rounded-full bg-blue-500/20 blur-3xl" />

        <div className="relative z-10 flex items-start justify-between gap-4">
          <div className="rounded-2xl border border-sky-400/25 bg-white/10 backdrop-blur-xs px-5 py-3.5 shadow-md">
            <BrandLogo tone="light" size="hero" showFullName />
          </div>
          <span className="inline-flex items-center gap-1.5 rounded-full border border-white/15 bg-white/10 px-3 py-1 text-xs text-blue-100 shrink-0">
            <Globe2 className="h-3.5 w-3.5 text-emerald-300" />
            Global Trade Ports
          </span>
        </div>

        <div className="relative z-10 space-y-6 max-w-xl animate-fade-up">
          <div className="space-y-3">
            <div className="inline-flex items-center gap-2 rounded-full border border-emerald-400/25 bg-emerald-400/10 px-3 py-1 text-xs font-medium text-emerald-200">
              <Anchor className="h-3.5 w-3.5" />
              Pre-Dispatch Compliance Standard
            </div>

            <h1 className="text-3xl font-bold leading-tight tracking-tight text-white">
              Every Document. Every Authority. Every Shipment.{' '}
              <span className="text-sky-300">Verified.</span>
            </h1>
            <p className="text-sm text-slate-300 leading-relaxed">
              <strong className="text-white font-semibold">FABRIVA</strong> brings fabric and apparel
              exporters, issuing banks, port authorities, and buyers into one tamper-evident
              clearance workspace.
            </p>
          </div>

          <div className="rounded-2xl border border-white/15 bg-white/8 backdrop-blur-xs p-5 space-y-4">
            <div className="flex items-center justify-between text-xs">
              <span className="font-mono uppercase tracking-wider text-blue-200">
                4-Party Release Workflow
              </span>
              <span className="inline-flex items-center gap-1 rounded-full bg-emerald-400/15 border border-emerald-400/30 px-2.5 py-0.5 text-[11px] font-medium text-emerald-300">
                <CheckCircle2 className="h-3 w-3" />
                Two-Stage 3+2 Gate
              </span>
            </div>

            <div className="grid grid-cols-2 gap-2.5">
              {WORKFLOW_STEPS.map((step, idx) => {
                const Icon = step.icon;
                return (
                  <div
                    key={step.title}
                    className="rounded-xl border border-white/10 bg-white/6 p-3 flex items-start gap-2.5"
                  >
                    <div className="rounded-lg bg-[#2563EB]/30 border border-blue-400/30 p-1.5 text-blue-200 shrink-0">
                      <Icon className="h-3.5 w-3.5" />
                    </div>
                    <div className="min-w-0">
                      <div className="text-xs font-semibold text-white">
                        {idx + 1}. {step.title}
                      </div>
                      <div className="text-[11px] text-slate-300 mt-0.5 leading-snug">{step.desc}</div>
                    </div>
                  </div>
                );
              })}
            </div>

            <div className="pt-2 border-t border-white/10">
              <div className="text-[11px] text-slate-300 mb-2">Mandatory shipping packet</div>
              <div className="flex flex-wrap gap-1.5">
                {REQUIRED_DOCS.map((doc) => (
                  <span
                    key={doc}
                    className="inline-flex items-center gap-1 rounded-md bg-white/10 px-2 py-1 text-[11px] text-slate-100"
                  >
                    <span className="h-1.5 w-1.5 rounded-full bg-emerald-400" />
                    {doc}
                  </span>
                ))}
              </div>
            </div>
          </div>
        </div>

        <div className="relative z-10 flex items-center gap-2 text-xs text-slate-300/90">
          <ShieldCheck className="h-4 w-4 text-emerald-400 shrink-0" />
          Tamper-evident record integrity for apparel exporters &amp; trade partners worldwide
        </div>
      </div>

      <div className="lg:col-span-6 flex items-center justify-center p-5 sm:p-10">
        <div className="w-full max-w-md space-y-5 animate-fade-up">
          <div className="lg:hidden flex flex-col items-center text-center gap-2.5 pt-2">
            <div className="rounded-2xl border border-blue-200/80 bg-white px-4 py-3 shadow-2xs">
              <BrandLogo tone="dark" size="lg" showFullName />
            </div>
            <p className="text-xs font-medium text-slate-600">
              Every Document. Every Authority. Every Shipment. Verified.
            </p>
          </div>

          <Card className="p-6 sm:p-8 shadow-sm border-slate-200/90">
            <div className="mb-6">
              <div className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 border border-emerald-200 px-2.5 py-0.5 text-[11px] font-medium text-emerald-700 mb-2.5">
                <KeyRound className="h-3 w-3" />
                Authorized Workspace Sign In
              </div>
              <h2 className="text-2xl font-bold text-slate-900 tracking-tight">
                Access{' '}
                <span className="bg-gradient-to-r from-[#2563EB] to-[#0284C7] bg-clip-text text-transparent font-black tracking-wide">
                  FABRIVA
                </span>
              </h2>
              <p className="text-sm text-slate-500 mt-1">
                Sign in with your assigned work account to manage orders and documents.
              </p>
            </div>

            {sessionMessage && !error && (
              <div className="mb-4 flex items-start justify-between gap-2 rounded-lg border border-amber-300 bg-amber-50 px-3.5 py-2.5 text-sm text-amber-900">
                <span>{sessionMessage}</span>
                <button
                  type="button"
                  onClick={clearSessionMessage}
                  className="text-xs font-semibold underline shrink-0 cursor-pointer"
                >
                  Dismiss
                </button>
              </div>
            )}

            {error && (
              <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3.5 py-2.5 text-sm text-red-700">
                {error}
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-4">
              <div>
                <FieldLabel htmlFor="email" label="Work Email" required />
                <Input
                  id="email"
                  type="email"
                  required
                  autoComplete="username"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="name@company.com"
                />
              </div>

              <div>
                <FieldLabel htmlFor="password" label="Password" required />
                <div className="relative">
                  <Input
                    id="password"
                    type={showPass ? 'text' : 'password'}
                    required
                    autoComplete="current-password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder="Enter your password"
                    className="pr-10"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPass((v) => !v)}
                    aria-label={showPass ? 'Hide password' : 'Show password'}
                    className="absolute right-2.5 top-2.5 text-slate-400 hover:text-slate-600 cursor-pointer"
                  >
                    {showPass ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                </div>
              </div>

              {needsTotp && (
                <div className="space-y-2">
                  {useRecovery ? (
                    <div>
                      <FieldLabel htmlFor="recovery_code" label="One-Time Recovery Code" required />
                      <Input
                        id="recovery_code"
                        type="text"
                        required
                        autoFocus
                        value={recoveryCode}
                        onChange={(e) => setRecoveryCode(e.target.value.toUpperCase())}
                        placeholder="XXXX-XXXX"
                        className="font-mono tracking-widest text-center"
                      />
                      <p className="mt-1 text-[11px] text-slate-500">
                        Signs you in once without disabling 2FA.
                      </p>
                    </div>
                  ) : (
                    <div>
                      <FieldLabel htmlFor="totp_code" label="Authenticator Code (6 digits)" required />
                      <Input
                        id="totp_code"
                        type="text"
                        inputMode="numeric"
                        pattern="\d{6}"
                        maxLength={6}
                        required
                        autoFocus
                        value={totpCode}
                        onChange={(e) => setTotpCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                        placeholder="123456"
                        className="font-mono tracking-widest text-center"
                      />
                    </div>
                  )}
                  <button
                    type="button"
                    onClick={() => {
                      setUseRecovery((v) => !v);
                      setError(null);
                    }}
                    className="text-xs font-medium text-[#2563EB] hover:underline cursor-pointer"
                  >
                    {useRecovery ? 'Use authenticator app code instead' : 'Use a one-time recovery code instead'}
                  </button>
                </div>
              )}

              <div className="flex items-center justify-between pt-0.5">
                <label className="inline-flex items-center gap-2 text-xs text-slate-600 cursor-pointer select-none">
                  <input
                    type="checkbox"
                    checked={rememberMe}
                    onChange={(e) => setRememberMe(e.target.checked)}
                    className="h-4 w-4 rounded border-slate-300 text-[#2563EB] focus:ring-blue-500/30 cursor-pointer"
                  />
                  Remember my email
                </label>
                <button
                  type="button"
                  onClick={() => setForgotOpen(true)}
                  className="text-xs font-medium text-[#2563EB] hover:underline cursor-pointer"
                >
                  Forgot password?
                </button>
              </div>

              <Button type="submit" disabled={submitting} className="w-full py-2.5">
                <Lock className="h-4 w-4" />
                {submitting ? 'Signing in...' : 'Sign In to Workspace'}
              </Button>
            </form>
          </Card>

          <div className="flex items-center justify-center gap-4 text-[11px] text-slate-500">
            <span className="inline-flex items-center gap-1">
              <ShieldCheck className="h-3.5 w-3.5 text-emerald-600" />
              Protected Session
            </span>
            <span>·</span>
            <span>Account issues? Contact your system administrator.</span>
          </div>
        </div>
      </div>

      <Modal open={forgotOpen} title="Password Reset Assistance" onClose={() => setForgotOpen(false)}>
        <div className="space-y-3 text-sm text-slate-600">
          <p>
            Self-service <strong>email password reset is not configured</strong> on this deployment (no SMTP server is attached).
          </p>
          <p>
            To regain access, contact your organization&apos;s administrator to reset your password or clear a temporary lockout from the <strong>Team &amp; Roles</strong> panel.
          </p>
          <p className="text-xs text-slate-500">
            If you still know your password and lost your authenticator app, sign in with your email and password first and choose <strong>Use a one-time recovery code</strong>.
          </p>
          <div className="flex justify-end pt-2">
            <Button onClick={() => setForgotOpen(false)}>Got it</Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
