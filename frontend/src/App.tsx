import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './auth/AuthContext';
import { AppShell } from './components/AppShell';
import { ProtectedRoute, RoleRoute } from './components/RouteGuards';
import { ToastProvider } from './components/ToastProvider';
import { DashboardPage } from './pages/DashboardPage';
import { LoginPage } from './pages/LoginPage';
import { ProfilePage } from './pages/ProfilePage';
import { ShipmentDetailPage } from './pages/ShipmentDetailPage';
import { UsersAdminPage } from './pages/UsersAdminPage';
import { VerifyPage } from './pages/VerifyPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false,
      staleTime: 10_000,
    },
  },
});

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <ToastProvider>
        <AuthProvider>
          <BrowserRouter>
            <Routes>
              <Route path="/login" element={<LoginPage />} />

              <Route element={<ProtectedRoute />}>
                <Route element={<AppShell />}>
                  <Route path="/dashboard" element={<DashboardPage />} />
                  <Route path="/shipments/:id" element={<ShipmentDetailPage />} />
                  <Route path="/profile" element={<ProfilePage />} />

                  <Route element={<RoleRoute allowedRoles={['Buyer', 'Bank', 'Exporter']} />}>
                    <Route path="/verify" element={<VerifyPage />} />
                  </Route>

                  <Route element={<RoleRoute allowedRoles={['Admin']} />}>
                    <Route path="/admin/users" element={<UsersAdminPage />} />
                  </Route>
                </Route>
              </Route>

              <Route path="*" element={<Navigate to="/dashboard" replace />} />
            </Routes>
          </BrowserRouter>
        </AuthProvider>
      </ToastProvider>
    </QueryClientProvider>
  );
}

export default App;
