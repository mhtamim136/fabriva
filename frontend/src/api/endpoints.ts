import { apiRequest } from './client';
import type {
  AttestStatus,
  DocumentDto,
  DocumentType,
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

export const documentsApi = {
  getByShipment: (shipmentId: string) =>
    apiRequest<DocumentDto[]>(`/api/shipments/${shipmentId}/documents`),
  getById: (id: string) => apiRequest<DocumentDto>(`/api/documents/${id}`),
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
