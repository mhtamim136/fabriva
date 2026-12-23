import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';
import type { DocumentType, UserRole } from '../types/api';

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatCurrency(amount: number) {
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD',
  }).format(amount);
}

export const DHAKA_TIMEZONE = 'Asia/Dhaka';

function parseUtcDate(value: string): Date {
  const trimmed = value.trim();
  // SQL Server DateTime strings serialize without 'Z'; treat naive timestamps as UTC so Dhaka conversion is consistent.
  const hasZone = /[zZ]$|[+-]\d{2}:?\d{2}$/.test(trimmed);
  const dateOnly = /^\d{4}-\d{2}-\d{2}$/.test(trimmed);
  const normalized = hasZone || dateOnly ? trimmed : `${trimmed}Z`;
  return new Date(normalized);
}

export function formatDate(value: string | null | undefined) {
  if (!value) return '—';
  const d = parseUtcDate(value);
  if (Number.isNaN(d.getTime())) return value;
  return d.toLocaleDateString('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    timeZone: DHAKA_TIMEZONE,
  });
}

export function formatDateTime(value: string | null | undefined) {
  if (!value) return '—';
  const d = parseUtcDate(value);
  if (Number.isNaN(d.getTime())) return value;
  const formatted = d.toLocaleString('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZone: DHAKA_TIMEZONE,
  });
  return `${formatted} (BST)`;
}

export const ORDER_STATUS_LABELS: Record<string, string> = {
  Pending: 'Pending',
  InProduction: 'In Production',
  Shipped: 'Shipped',
  Delivered: 'Delivered',
};

export const SHIPMENT_STATUS_LABELS: Record<string, string> = {
  Created: 'Created',
  LoadingApproved: 'Loading Approved',
  Dispatched: 'Dispatched',
  Delivered: 'Delivered',
};

export const PRECHECK_LABELS: Record<string, string> = {
  Passed: 'Checks Passed',
  Failed: 'Mismatch Found',
  NeedsReview: 'Needs Manual Review',
  NotRun: 'Not Checked',
};

export function toDateInputValue(value: string | null | undefined) {
  if (!value) return '';
  return value.slice(0, 10);
}

export function shortHash(value: string | null | undefined, head = 10, tail = 8) {
  if (!value) return '—';
  if (value.length <= head + tail + 3) return value;
  return `${value.slice(0, head)}...${value.slice(-tail)}`;
}

export function requiredAttesterFor(docType: DocumentType): UserRole {
  return docType === 'LC' || docType === 'CommercialInvoice' || docType === 'PackingList'
    ? 'Bank'
    : 'Admin';
}

export function canAttestDocType(role: UserRole | undefined, docType: DocumentType) {
  if (!role) return false;
  return requiredAttesterFor(docType) === role;
}

export function getTimeGreeting(date = new Date()) {
  const hour = date.getHours();
  if (hour >= 5 && hour < 12) return 'Good morning';
  if (hour >= 12 && hour < 17) return 'Good afternoon';
  if (hour >= 17 && hour < 21) return 'Good evening';
  return 'Good night';
}

export function getFirstName(fullName: string | undefined) {
  if (!fullName) return '';
  return fullName.trim().split(/\s+/)[0] ?? fullName;
}
