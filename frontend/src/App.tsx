import { useEffect } from 'react';
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './auth/AuthContext';
import { AppShell } from './components/AppShell';
import { ProtectedRoute, RoleRoute } from './components/RouteGuards';
import { ToastProvider } from './components/ToastProvider';
import { BuyersPage } from './pages/BuyersPage';
import { DashboardPage } from './pages/DashboardPage';
import { LoginPage } from './pages/LoginPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { OrdersPage } from './pages/OrdersPage';
import { ProfilePage } from './pages/ProfilePage';
import { ShipmentsPage } from './pages/ShipmentsPage';
import { ShipmentDetailPage } from './pages/ShipmentDetailPage';
import { UsersAdminPage } from './pages/UsersAdminPage';
import { VerifyPage } from './pages/VerifyPage';

function ScrollToTop() {
  const { pathname } = useLocation();
  useEffect(() => {
    window.scrollTo({ top: 0, left: 0, behavior: 'auto' });
  }, [pathname]);
  return null;
}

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
            <ScrollToTop />
            <Routes>
              <Route path="/" element={<Navigate to="/dashboard" replace />} />
              <Route path="/login" element={<LoginPage />} />

              <Route element={<ProtectedRoute />}>
                <Route element={<AppShell />}>
                  <Route path="/dashboard" element={<DashboardPage />} />
                  <Route path="/shipments" element={<ShipmentsPage />} />
                  <Route path="/shipments/:id" element={<ShipmentDetailPage />} />
                  <Route path="/profile" element={<ProfilePage />} />

                  <Route element={<RoleRoute allowedRoles={['Exporter', 'Admin']} />}>
                    <Route path="/buyers" element={<BuyersPage />} />
                  </Route>

                  <Route element={<RoleRoute allowedRoles={['Exporter', 'Buyer', 'Admin']} />}>
                    <Route path="/orders" element={<OrdersPage />} />
                  </Route>

                  <Route element={<RoleRoute allowedRoles={['Buyer', 'Bank', 'Exporter', 'Admin']} />}>
                    <Route path="/verify" element={<VerifyPage />} />
                  </Route>

                  <Route element={<RoleRoute allowedRoles={['Admin']} />}>
                    <Route path="/admin/users" element={<UsersAdminPage />} />
                  </Route>
                </Route>
              </Route>

              <Route path="*" element={<NotFoundPage />} />
            </Routes>
          </BrowserRouter>
        </AuthProvider>
      </ToastProvider>
    </QueryClientProvider>
  );
}

export default App;
