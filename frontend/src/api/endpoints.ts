import { apiRequest } from './client';
import type { UserDto, UserProfileDto, UserRole } from '../types/api';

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
