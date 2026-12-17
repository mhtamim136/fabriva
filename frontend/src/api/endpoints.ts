import { apiRequest } from './client';
import type {
  BuyerDto,
  DispatchResultDto,
  ExportOrderDto,
  OrderStatus,
  ShipmentDto,
  ShipmentHistoryDto,
  UserDto,
  UserProfileDto,
  UserRole,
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

export const ordersApi = {
  getAll: () => apiRequest<ExportOrderDto[]>('/api/export-orders'),
  getById: (id: string) => apiRequest<ExportOrderDto>(`/api/export-orders/${id}`),
  create: (payload: {
    order_number: string;
    buyer_id: string;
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
