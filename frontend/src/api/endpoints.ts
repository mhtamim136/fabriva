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
  ShipmentDto,
  ShipmentHistoryDto,
  UserDto,
  UserProfileDto,
  UserRole,
  VerifyDocumentResultDto,
} from '../types/api';

export const authApi = {
  login: (payload: { email: string; password: string }) =>
    apiRequest<{ message: string; user: UserDto }>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  me: () => apiRequest<{ user: UserDto }>('/api/auth/me'),
  logout: () =>
    apiRequest<{ message: string }>('/api/auth/logout', { method: 'POST' }),
  register: (payload: { name: string; email: string; password: string; role: UserRole }) =>
    apiRequest<{ message: string; user: UserDto }>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
};

export const usersApi = {
  getAll: () => apiRequest<UserDto[]>('/api/users'),
  getById: (id: string) => apiRequest<UserDto>(`/api/users/${id}`),
  getProfile: (id: string) => apiRequest<UserProfileDto>(`/api/users/${id}/profile`),
  updateProfile: (
    id: string,
    payload: {
      name?: string | null;
      first_name: string | null;
      last_name: string | null;
      address: string | null;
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

export const shipmentsApi = {
  getAll: () => apiRequest<ShipmentDto[]>('/api/shipments'),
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
  getAll: () => apiRequest<BuyerDto[]>('/api/buyers'),
  getById: (id: string) => apiRequest<BuyerDto>(`/api/buyers/${id}`),
  create: (payload: {
    user_id: string | null;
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
      name: string;
      country: string;
      email: string;
      contact_person: string | null;
    },
  ) =>
    apiRequest<{ message: string; buyer: BuyerDto }>(`/api/buyers/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
};

export const banksApi = {
  getAll: () => apiRequest<BankDto[]>('/api/banks'),
  getById: (id: string) => apiRequest<BankDto>(`/api/banks/${id}`),
};

export const ordersApi = {
  getAll: () => apiRequest<ExportOrderDto[]>('/api/export-orders'),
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
  upload: (shipmentId: string, documentType: DocumentType, file: File) => {
    const form = new FormData();
    form.append('document_type', documentType);
    form.append('file', file);
    return apiRequest<{ message: string; document: DocumentDto }>(
      `/api/shipments/${shipmentId}/documents`,
      { method: 'POST', body: form },
    );
  },
  attest: (id: string, decision: Exclude<AttestStatus, 'Pending'>) =>
    apiRequest<{ message: string; document: DocumentDto }>(`/api/documents/${id}/attest`, {
      method: 'POST',
      body: JSON.stringify({ decision }),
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
