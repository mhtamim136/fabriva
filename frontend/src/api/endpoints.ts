import { apiRequest } from './client';
import type {
  ApproveLoadingResultDto,
  AttestStatus,
  BankDto,
  BuyerDto,
  DispatchResultDto,
  DocumentDto,
  DocumentType,
  ExportOrderDto,
  OrderStatus,
  PagedResultDto,
  ShipmentDto,
  ShipmentHistoryDto,
  ShipmentStatus,
  UserDto,
  UserProfileDto,
  UserRole,
  VerifyDocumentResultDto,
} from '../types/api';

export async function fetchAllPages<T>(
  fetchPage: (page: number, pageSize: number) => Promise<PagedResultDto<T>>,
  pageSize = 100,
): Promise<T[]> {
  const first = await fetchPage(1, pageSize);
  const all = [...first.items];
  const totalPages = Math.min(first.totalPages || 1, 50);
  for (let p = 2; p <= totalPages; p++) {
    const next = await fetchPage(p, pageSize);
    all.push(...next.items);
  }
  return all;
}

export const authApi = {
  login: (payload: { email: string; password: string; totp_code?: string }) =>
    apiRequest<{ message: string; user: UserDto }>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  setupTwoFactor: (password: string) =>
    apiRequest<{ message: string; secret: string; otpauth_uri: string; already_enabled: boolean }>(
      '/api/auth/2fa/setup',
      {
        method: 'POST',
        body: JSON.stringify({ password }),
      },
    ),
  enableTwoFactor: (password: string, code: string) =>
    apiRequest<{ message: string; two_factor_enabled: boolean; recovery_codes?: string[] }>(
      '/api/auth/2fa/enable',
      {
        method: 'POST',
        body: JSON.stringify({ password, code }),
      },
    ),
  recoverTwoFactor: (email: string, password: string, recovery_code: string) =>
    apiRequest<{ message: string; user: UserDto; remaining_recovery_codes: number }>(
      '/api/auth/2fa/recover',
      {
        method: 'POST',
        body: JSON.stringify({ email, password, recovery_code }),
      },
    ),
  disableTwoFactor: (password: string, code: string) =>
    apiRequest<{ message: string; two_factor_enabled: boolean }>('/api/auth/2fa/disable', {
      method: 'POST',
      body: JSON.stringify({ password, code }),
    }),
  me: () => apiRequest<{ user: UserDto }>('/api/auth/me'),
  logout: () =>
    apiRequest<{ message: string }>('/api/auth/logout', { method: 'POST' }),
  register: (payload: { name: string; email: string; password: string; role: UserRole; office_address?: string | null }) =>
    apiRequest<{ message: string; user: UserDto }>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
};

export const usersApi = {
  getAll: (page = 1, pageSize = 20, search?: string) => {
    const qs = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (search?.trim()) qs.set('search', search.trim());
    return apiRequest<PagedResultDto<UserDto>>(`/api/users?${qs.toString()}`);
  },
  getById: (id: string) => apiRequest<UserDto>(`/api/users/${id}`),
  updateStatus: (id: string, is_active: boolean) =>
    apiRequest<{ message: string; user: UserDto }>(`/api/users/${id}/status`, {
      method: 'PUT',
      body: JSON.stringify({ is_active }),
    }),
  updateRole: (id: string, role: UserRole) =>
    apiRequest<{ message: string; user: UserDto }>(`/api/users/${id}/role`, {
      method: 'PUT',
      body: JSON.stringify({ role }),
    }),
  resetPassword: (id: string, new_password: string) =>
    apiRequest<{ message: string }>(`/api/users/${id}/reset-password`, {
      method: 'PUT',
      body: JSON.stringify({ new_password }),
    }),
  getProfile: (id: string) => apiRequest<UserProfileDto>(`/api/users/${id}/profile`),
  updateProfile: (
    id: string,
    payload: {
      name?: string | null;
      first_name: string | null;
      last_name: string | null;
      address: string | null;
      phone?: string | null;
    },
  ) =>
    apiRequest<{ message: string; profile: UserProfileDto }>(`/api/users/${id}/profile`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
  changePassword: (
    id: string,
    payload: { current_password: string; new_password: string },
  ) =>
    apiRequest<{ message: string }>(`/api/users/${id}/password`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
};

export const dashboardApi = {
  getSummary: () =>
    apiRequest<{
      activeShipmentsCount: number;
      deliveredShipmentsCount?: number;
      totalShipmentsCount?: number;
      readyToLoadCount: number;
      readyToDispatchCount: number;
      dispatchedToConfirmCount: number;
      ordersCount: number;
      ordersInProductionCount: number;
      buyersCount: number;
      totalDocSlots: number;
      approvedSlots: number;
      uploadedSlots: number;
      pendingSlots: number;
      readinessPct: number;
      actionQueueTotalCount: number;
      actionQueue: ShipmentDto[];
    }>('/api/dashboard/summary'),
};

export const shipmentsApi = {
  getAll: (page = 1, pageSize = 20, search?: string, status?: ShipmentStatus) => {
    const qs = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (search?.trim()) qs.set('search', search.trim());
    if (status) qs.set('status', status);
    return apiRequest<PagedResultDto<ShipmentDto>>(`/api/shipments?${qs.toString()}`);
  },
  getById: (id: string) => apiRequest<ShipmentDto>(`/api/shipments/${id}`),
  create: (payload: {
    shipment_number: string;
    export_order_id: string;
    bl_number: string | null;
    vessel: string | null;
    port_of_loading: string | null;
    port_of_discharge: string | null;
    etd: string | null;
  }) =>
    apiRequest<{ message: string; shipment: ShipmentDto }>('/api/shipments', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  update: (
    id: string,
    payload: {
      bl_number: string | null;
      vessel: string | null;
      port_of_loading: string | null;
      port_of_discharge: string | null;
      etd: string | null;
      shipment_amount?: number | null;
      row_version: string;
    },
  ) =>
    apiRequest<{ message: string; shipment: ShipmentDto }>(`/api/shipments/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
  approveLoading: (id: string) =>
    apiRequest<ApproveLoadingResultDto>(`/api/shipments/${id}/approve-loading`, { method: 'PUT' }),
  dispatch: (id: string) =>
    apiRequest<DispatchResultDto>(`/api/shipments/${id}/dispatch`, { method: 'PUT' }),
  deliver: (id: string) =>
    apiRequest<{ message: string; shipment: ShipmentDto }>(`/api/shipments/${id}/deliver`, {
      method: 'PUT',
    }),
  getHistory: (id: string) => apiRequest<ShipmentHistoryDto>(`/api/shipments/${id}/history`),
};

export const buyersApi = {
  getAll: (page = 1, pageSize = 20, search?: string) => {
    const qs = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (search?.trim()) qs.set('search', search.trim());
    return apiRequest<PagedResultDto<BuyerDto>>(`/api/buyers?${qs.toString()}`);
  },
  getById: (id: string) => apiRequest<BuyerDto>(`/api/buyers/${id}`),
  create: (payload: {
    user_id: string | null;
    exporter_user_id?: string | null;
    name: string;
    country: string;
    email: string;
    contact_person: string | null;
  }) =>
    apiRequest<{ message: string; buyer: BuyerDto }>('/api/buyers', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  update: (
    id: string,
    payload: {
      user_id: string | null;
      exporter_user_id?: string | null;
      name: string;
      country: string;
      email: string;
      contact_person: string | null;
      row_version: string;
    },
  ) =>
    apiRequest<{ message: string; buyer: BuyerDto }>(`/api/buyers/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
};

export const banksApi = {
  getAll: (page = 1, pageSize = 20) =>
    apiRequest<PagedResultDto<BankDto>>(`/api/banks?page=${page}&pageSize=${pageSize}`),
  getById: (id: string) => apiRequest<BankDto>(`/api/banks/${id}`),
};

export const ordersApi = {
  getAll: (page = 1, pageSize = 20, search?: string, status?: OrderStatus) => {
    const qs = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (search?.trim()) qs.set('search', search.trim());
    if (status) qs.set('status', status);
    return apiRequest<PagedResultDto<ExportOrderDto>>(`/api/export-orders?${qs.toString()}`);
  },
  getById: (id: string) => apiRequest<ExportOrderDto>(`/api/export-orders/${id}`),
  create: (payload: {
    order_number: string;
    buyer_id: string;
    advising_bank_id?: string | null;
    issuing_bank_name?: string | null;
    issuing_swift_bic?: string | null;
    product_description: string;
    quantity: number;
    total_amount: number;
    order_date: string | null;
  }) =>
    apiRequest<{ message: string; order: ExportOrderDto }>('/api/export-orders', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  update: (
    id: string,
    payload: {
      product_description: string;
      quantity: number;
      total_amount: number;
      order_date: string | null;
      status: OrderStatus | null;
      row_version: string;
    },
  ) =>
    apiRequest<{ message: string; order: ExportOrderDto }>(`/api/export-orders/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
};

export const documentsApi = {
  getByShipment: (shipmentId: string) =>
    apiRequest<DocumentDto[]>(`/api/shipments/${shipmentId}/documents`),
  getById: (id: string) => apiRequest<DocumentDto>(`/api/documents/${id}`),
  fileUrl: (id: string) => `/api/documents/${id}/file`,
  getReviewQueue: (page = 1, pageSize = 20) =>
    apiRequest<PagedResultDto<DocumentDto>>(`/api/documents/review-queue?page=${page}&pageSize=${pageSize}`),
  anchorLc: (
    shipmentId: string,
    payload: {
      lc_number: string;
      lc_amount: number;
      lc_currency: string;
      lc_expiry_date: string;
      partial_shipment_allowed: boolean;
      file: File;
    },
  ) => {
    const form = new FormData();
    form.append('lc_number', payload.lc_number);
    form.append('lc_amount', String(payload.lc_amount));
    form.append('lc_currency', payload.lc_currency);
    form.append('lc_expiry_date', payload.lc_expiry_date);
    form.append('partial_shipment_allowed', String(payload.partial_shipment_allowed));
    form.append('file', payload.file);
    return apiRequest<{ message: string; document: DocumentDto }>(
      `/api/shipments/${shipmentId}/lc`,
      { method: 'POST', body: form },
    );
  },
  upload: (shipmentId: string, documentType: DocumentType, file: File) => {
    const form = new FormData();
    form.append('document_type', documentType);
    form.append('file', file);
    return apiRequest<{ message: string; document: DocumentDto }>(
      `/api/shipments/${shipmentId}/documents`,
      { method: 'POST', body: form },
    );
  },
  attest: (
    id: string,
    decision: Exclude<AttestStatus, 'Pending' | 'Superseded'>,
    rowVersion: string,
    reason?: string,
  ) =>
    apiRequest<{ message: string; document: DocumentDto }>(`/api/documents/${id}/attest`, {
      method: 'POST',
      body: JSON.stringify({ decision, reason: reason?.trim() || null, row_version: rowVersion }),
    }),
  waive: (id: string, note: string, rowVersion: string) =>
    apiRequest<{ message: string; document: DocumentDto }>(`/api/documents/${id}/waive`, {
      method: 'POST',
      body: JSON.stringify({ note, row_version: rowVersion }),
    }),
  verify: (id: string, file: File) => {
    const form = new FormData();
    form.append('file', file);
    return apiRequest<VerifyDocumentResultDto>(`/api/documents/${id}/verify`, {
      method: 'POST',
      body: form,
    });
  },
  retryLedger: (id: string) =>
    apiRequest<{ message: string; document: DocumentDto }>(`/api/documents/${id}/retry-ledger`, {
      method: 'POST',
    }),
};
