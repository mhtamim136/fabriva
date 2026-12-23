import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { setUnauthorizedHandler } from '../api/client';
import { authApi } from '../api/endpoints';
import type { UserDto } from '../types/api';

interface AuthContextValue {
  user: UserDto | null;
  loading: boolean;
  sessionMessage: string | null;
  clearSessionMessage: () => void;
  login: (email: string, password: string, totpCode?: string) => Promise<UserDto>;
  recoverTwoFactor: (email: string, password: string, recoveryCode: string) => Promise<{ user: UserDto; remaining_recovery_codes: number }>;
  logout: () => Promise<void>;
  refreshMe: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [sessionMessage, setSessionMessage] = useState<string | null>(null);
  const queryClient = useQueryClient();

  const clearSessionMessage = useCallback(() => setSessionMessage(null), []);

  const refreshMe = useCallback(async () => {
    try {
      const res = await authApi.me();
      setUser(res.user);
    } catch {
      setUser(null);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    setUnauthorizedHandler((reason) => {
      setUser(null);
      setSessionMessage(reason ?? 'Your session expired. Please sign in again.');
      queryClient.clear();
    });
    void refreshMe();
  }, [queryClient, refreshMe]);

  const login = async (email: string, password: string, totpCode?: string) => {
    const res = await authApi.login({
      email,
      password,
      totp_code: totpCode?.trim() || undefined,
    });
    setSessionMessage(null);
    queryClient.clear();
    setUser(res.user);
    return res.user;
  };

  const recoverTwoFactor = async (email: string, password: string, recoveryCode: string) => {
    const res = await authApi.recoverTwoFactor(email, password, recoveryCode.trim());
    setSessionMessage(null);
    queryClient.clear();
    setUser(res.user);
    return { user: res.user, remaining_recovery_codes: res.remaining_recovery_codes };
  };

  const logout = async () => {
    try {
      await authApi.logout();
    } finally {
      setSessionMessage(null);
      setUser(null);
      queryClient.clear();
    }
  };

  return (
    <AuthContext.Provider value={{ user, loading, sessionMessage, clearSessionMessage, login, recoverTwoFactor, logout, refreshMe }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
