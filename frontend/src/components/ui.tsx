import { useEffect, useState, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes } from 'react';
import { createPortal } from 'react-dom';
import { Check, Copy, X } from 'lucide-react';
import { cn, shortHash } from '../lib/utils';

type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'danger' | 'success' | 'ghost';

const BUTTON_STYLES: Record<ButtonVariant, string> = {
  primary:
    'bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] text-white shadow-xs hover:shadow-md hover:from-[#3B82F6] hover:to-[#1D4ED8] disabled:from-blue-300 disabled:to-blue-300',
  secondary:
    'bg-[#0B2239] text-white shadow-xs hover:bg-[#133557] hover:shadow-md disabled:bg-slate-400',
  outline:
    'bg-white text-slate-700 border border-slate-300 shadow-2xs hover:bg-slate-50 hover:border-slate-400 disabled:opacity-50 disabled:text-slate-500',
  danger:
    'bg-[#DC2626] text-white shadow-xs hover:bg-[#B91C1C] hover:shadow-md disabled:bg-red-300',
  success:
    'bg-[#059669] text-white shadow-xs hover:bg-[#047857] hover:shadow-md disabled:bg-emerald-300',
  ghost:
    'text-slate-600 hover:bg-slate-100 hover:text-slate-900 disabled:opacity-50',
};

export function Button({
  variant = 'primary',
  size = 'md',
  className,
  children,
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: ButtonVariant;
  size?: 'sm' | 'md';
}) {
  return (
    <button
      {...props}
      className={cn(
        'inline-flex items-center justify-center gap-1.5 rounded-lg font-medium transition-all duration-150 ease-out hover:-translate-y-0.5 active:translate-y-0 active:scale-[0.98] disabled:hover:translate-y-0 disabled:active:scale-100 cursor-pointer disabled:cursor-not-allowed',
        size === 'sm' ? 'px-3 py-1.5 text-xs' : 'px-4 py-2 text-sm',
        BUTTON_STYLES[variant],
        className,
      )}
    >
      {children}
    </button>
  );
}

export function Card({ className, children }: { className?: string; children: ReactNode }) {
  return (
    <div className={cn('rounded-xl border border-slate-200/90 bg-white shadow-2xs', className)}>
      {children}
    </div>
  );
}

export function FieldLabel({ label, required, htmlFor }: { label: string; required?: boolean; htmlFor?: string }) {
  return (
    <label htmlFor={htmlFor} className="block text-xs font-medium text-slate-700 mb-1">
      {label}
      {required && <span className="text-red-500 ml-0.5">*</span>}
    </label>
  );
}

export function Input({ className, ...props }: InputHTMLAttributes<HTMLInputElement>) {
  return (
    <input
      {...props}
      className={cn(
        'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 placeholder:text-slate-400 focus:border-[#2563EB] focus:outline-none focus:ring-2 focus:ring-blue-500/20 disabled:bg-slate-100 disabled:text-slate-500',
        className,
      )}
    />
  );
}

export function Select({ className, children, ...props }: SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <select
      {...props}
      className={cn(
        'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-[#2563EB] focus:outline-none focus:ring-2 focus:ring-blue-500/20 disabled:bg-slate-100',
        className,
      )}
    >
      {children}
    </select>
  );
}

type StatusTone = 'emerald' | 'amber' | 'crimson' | 'indigo' | 'navy' | 'slate';

const STATUS_TONES: Record<StatusTone, string> = {
  emerald: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  amber: 'bg-amber-50 text-amber-700 border-amber-200',
  crimson: 'bg-red-50 text-red-700 border-red-200',
  indigo: 'bg-indigo-50 text-indigo-700 border-indigo-200',
  navy: 'bg-[#0C2238] text-white border-[#0C2238]',
  slate: 'bg-slate-100 text-slate-700 border-slate-200',
};

const STATUS_MAP: Record<string, StatusTone> = {
  Verified: 'emerald',
  VerifiedOnLedger: 'emerald',
  Passed: 'emerald',
  Attested: 'emerald',
  Registered: 'emerald',
  Delivered: 'emerald',
  Ledger: 'emerald',
  Pending: 'amber',
  NotAttested: 'amber',
  NeedsReview: 'amber',
  LedgerUnavailable_CacheOnly: 'amber',
  InProduction: 'amber',
  Uploaded: 'amber',
  DatabaseFallback: 'amber',
  Tampered: 'crimson',
  IntegrityMismatch: 'crimson',
  Rejected: 'crimson',
  Failed: 'crimson',
  Superseded: 'slate',
  NotRun: 'slate',
  Dispatched: 'indigo',
  LoadingApproved: 'indigo',
  Shipped: 'indigo',
  Created: 'slate',
  Exporter: 'indigo',
  Buyer: 'emerald',
  Bank: 'amber',
  Admin: 'navy',
};

const STATUS_DISPLAY: Record<string, string> = {
  InProduction: 'In Production',
  LoadingApproved: 'Loading Approved',
  NotAttested: 'Not Approved',
  Attested: 'Approved',
  DatabaseFallback: 'Local Record',
  Ledger: 'Synced',
  VerifiedOnLedger: 'Verified on Ledger',
  LedgerUnavailable_CacheOnly: 'Verified (Local)',
  IntegrityMismatch: 'Integrity Mismatch',
  NeedsReview: 'Needs Review',
  NotRun: 'Not Checked',
  Inactive: 'Deactivated',
  Active: 'Active',
  PendingReview: 'Pending Review',
  WaitingUpload: 'Waiting Upload',
  SyncPending: 'Sync Pending',
  SyncFailed: 'Sync Failed',
};

export function Skeleton({ className }: { className?: string }) {
  return <div className={cn('animate-pulse rounded-md bg-slate-200/80', className)} />;
}

export function StatusBadge({
  value,
  label,
  className,
}: {
  value: string;
  label?: string;
  className?: string;
}) {
  const tone = STATUS_MAP[value] ?? 'slate';
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-full border px-2.5 py-0.5 text-xs font-medium whitespace-nowrap',
        STATUS_TONES[tone],
        className,
      )}
    >
      <span className="h-1.5 w-1.5 rounded-full bg-current opacity-80" />
      {label ?? STATUS_DISPLAY[value] ?? value}
    </span>
  );
}

export function HashChip({ value, label }: { value: string | null | undefined; label?: string }) {
  const [copied, setCopied] = useState(false);

  if (!value) {
    return <span className="text-xs text-slate-400 font-mono">—</span>;
  }

  const copy = async () => {
    await navigator.clipboard.writeText(value);
    setCopied(true);
    setTimeout(() => setCopied(false), 1500);
  };

  return (
    <button
      type="button"
      onClick={copy}
      title={value}
      className="inline-flex items-center gap-1.5 rounded-md border border-slate-200 bg-white px-2 py-0.5 font-mono text-xs text-slate-700 hover:bg-slate-100 cursor-pointer"
    >
      {label && <span className="text-slate-400 font-sans text-[11px]">{label}:</span>}
      <span>{shortHash(value)}</span>
      {copied ? <Check className="h-3 w-3 text-emerald-600" /> : <Copy className="h-3 w-3 text-slate-400" />}
    </button>
  );
}

export function Modal({
  open,
  title,
  onClose,
  children,
  maxWidth = 'max-w-lg',
}: {
  open: boolean;
  title: string;
  onClose: () => void;
  children: ReactNode;
  maxWidth?: string;
}) {
  useEffect(() => {
    if (!open) return;
    const prevOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && !e.defaultPrevented) onClose();
    };
    window.addEventListener('keydown', onKeyDown);

    return () => {
      document.body.style.overflow = prevOverflow;
      window.removeEventListener('keydown', onKeyDown);
    };
  }, [open, onClose]);

  if (!open) return null;

  return createPortal(
    <div
      className="fixed inset-0 z-[100] flex items-center justify-center bg-slate-900/60 backdrop-blur-[1px] p-4 overflow-y-auto"
      onClick={onClose}
      role="dialog"
      aria-modal="true"
      aria-label={title}
    >
      <div
        className={cn('w-full rounded-xl border border-slate-200 bg-white shadow-2xl my-auto', maxWidth)}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="flex items-center justify-between border-b border-slate-200 px-5 py-3.5">
          <h3 className="text-base font-semibold text-slate-900">{title}</h3>
          <button
            type="button"
            onClick={onClose}
            aria-label="Close modal"
            className="rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600 cursor-pointer"
          >
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="p-5 max-h-[82vh] overflow-y-auto">{children}</div>
      </div>
    </div>,
    document.body,
  );
}

export function PageHeader({
  title,
  subtitle,
  action,
}: {
  title: string;
  subtitle?: string;
  action?: ReactNode;
}) {
  return (
    <div className="flex flex-wrap items-start justify-between gap-4 mb-6">
      <div>
        <h1 className="text-xl font-semibold text-slate-900 tracking-tight">{title}</h1>
        {subtitle && <p className="mt-1 text-sm text-slate-500">{subtitle}</p>}
      </div>
      {action && <div className="flex items-center gap-2">{action}</div>}
    </div>
  );
}
