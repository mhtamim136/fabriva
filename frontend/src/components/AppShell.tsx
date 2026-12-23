import { useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Anchor,
  Building2,
  ChevronRight,
  ClipboardList,
  LayoutDashboard,
  LogOut,
  Menu,
  ShieldCheck,
  UserCog,
  Users,
  X,
} from 'lucide-react';
import { useAuth } from '../auth/AuthContext';
import { cn, getFirstName, getTimeGreeting } from '../lib/utils';
import type { UserRole } from '../types/api';
import { BrandLogo, InitialsBadge } from './BrandMark';
import { StatusBadge } from './ui';

interface NavItem {
  to: string;
  label: string;
  shortLabel: string;
  section: string;
  icon: typeof LayoutDashboard;
  roles?: UserRole[];
}

const NAV_ITEMS: NavItem[] = [
  { to: '/dashboard', label: 'Dashboard', shortLabel: 'Home', section: 'Workspace', icon: LayoutDashboard },
  { to: '/buyers', label: 'Buyers', shortLabel: 'Buyers', section: 'Workspace', icon: Building2, roles: ['Exporter', 'Admin'] },
  { to: '/orders', label: 'Export Orders', shortLabel: 'Orders', section: 'Workspace', icon: ClipboardList, roles: ['Exporter', 'Buyer', 'Admin'] },
  { to: '/shipments', label: 'Shipments', shortLabel: 'Shipments', section: 'Compliance', icon: Anchor },
  { to: '/verify', label: 'Verify Document', shortLabel: 'Verify', section: 'Compliance', icon: ShieldCheck, roles: ['Buyer', 'Bank', 'Exporter', 'Admin'] },
  { to: '/admin/users', label: 'Team & Roles', shortLabel: 'Team', section: 'Account', icon: Users, roles: ['Admin'] },
  { to: '/profile', label: 'Profile & Security', shortLabel: 'Profile', section: 'Account', icon: UserCog },
];

const ROUTE_TITLES: Record<string, string> = {
  '/dashboard': 'Dashboard',
  '/buyers': 'International Buyers',
  '/orders': 'Export Orders',
  '/shipments': 'Shipments & Clearance',
  '/verify': 'Verify Document',
  '/admin/users': 'Team & Roles',
  '/profile': 'Profile & Security',
};

export function AppShell() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [mobileOpen, setMobileOpen] = useState(false);

  const visibleItems = NAV_ITEMS.filter(
    (item) => !item.roles || (user && item.roles.includes(user.role)),
  );
  const mobileBottomItems = visibleItems
    .filter((item) =>
      ['/dashboard', '/orders', '/shipments', '/verify', '/profile'].includes(item.to),
    )
    .slice(0, 4);
  const sections = ['Workspace', 'Compliance', 'Account'];

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  const pageTitle =
    location.pathname.startsWith('/shipments/')
      ? 'Shipment Workspace'
      : (ROUTE_TITLES[location.pathname] ?? 'FABRIVA');

  const greeting = user ? `${getTimeGreeting()}, ${getFirstName(user.name)}` : '';

  const sidebarContent = (
    <div className="flex h-full flex-col bg-[#0B2239] text-slate-200 select-none">
      <div className="flex items-center justify-between px-5 py-4 border-b border-white/10 bg-[#081A2C] shrink-0">
        <Link to="/dashboard" onClick={() => setMobileOpen(false)}>
          <BrandLogo tone="light" />
        </Link>
        <button
          type="button"
          onClick={() => setMobileOpen(false)}
          aria-label="Close navigation"
          className="lg:hidden rounded-lg p-1.5 text-slate-300 hover:bg-white/10 hover:text-white cursor-pointer"
        >
          <X className="h-4 w-4" />
        </button>
      </div>

      <nav className="flex-1 px-3 py-4 space-y-5 overflow-y-auto">
        {sections.map((section) => {
          const items = visibleItems.filter((i) => i.section === section);
          if (items.length === 0) return null;
          return (
            <div key={section}>
              <div className="px-3 mb-1.5 text-[10px] font-semibold uppercase tracking-wider text-slate-400/80">
                {section}
              </div>
              <div className="space-y-1">
                {items.map((item) => {
                  const Icon = item.icon;
                  return (
                    <NavLink
                      key={item.to}
                      to={item.to}
                      onClick={() => setMobileOpen(false)}
                      className={({ isActive }) =>
                        cn(
                          'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-all duration-150',
                          isActive
                            ? 'bg-gradient-to-r from-[#2563EB] to-[#1D4ED8] text-white shadow-sm'
                            : 'text-slate-300 hover:bg-white/10 hover:text-white',
                        )
                      }
                    >
                      <Icon className="h-4 w-4 shrink-0" />
                      <span>{item.label}</span>
                    </NavLink>
                  );
                })}
              </div>
            </div>
          );
        })}
      </nav>

      {user && (
        <div className="border-t border-white/10 p-3.5 shrink-0 bg-[#081A2C] space-y-2.5">
          <div className="flex items-center justify-between px-1">
            <span className="text-[11px] font-medium text-slate-400">Active Role</span>
            <StatusBadge value={user.role} />
          </div>
          <button
            type="button"
            onClick={handleLogout}
            className="w-full inline-flex items-center justify-center gap-2 rounded-lg border border-white/15 bg-white/5 px-3 py-2 text-xs font-medium text-slate-200 hover:bg-red-500/20 hover:border-red-400/40 hover:text-red-100 transition-all duration-150 cursor-pointer"
          >
            <LogOut className="h-3.5 w-3.5" />
            Sign out
          </button>
        </div>
      )}
    </div>
  );

  return (
    <div className="min-h-screen flex bg-[#F4F6FA]">
      <aside className="hidden lg:flex lg:w-64 lg:shrink-0 lg:sticky lg:top-0 lg:h-screen">
        <div className="w-full h-full">{sidebarContent}</div>
      </aside>

      {mobileOpen && (
        <div className="fixed inset-0 z-50 flex lg:hidden">
          <div
            className="fixed inset-0 bg-slate-900/55 backdrop-blur-[1px]"
            onClick={() => setMobileOpen(false)}
          />
          <aside className="relative z-10 w-72 max-w-[82vw] h-full shadow-2xl">
            {sidebarContent}
          </aside>
        </div>
      )}

      <div className="flex-1 flex flex-col min-w-0">
        <header className="sticky top-0 z-20 flex items-center justify-between gap-3 border-b border-slate-200 bg-white/95 backdrop-blur-xs px-4 lg:px-8 py-2.5">
          <div className="flex items-center gap-3 min-w-0">
            <button
              type="button"
              onClick={() => setMobileOpen(true)}
              aria-label="Open menu"
              className="lg:hidden rounded-lg border border-slate-200 bg-white p-2 text-slate-700 hover:bg-slate-50 cursor-pointer shrink-0"
            >
              <Menu className="h-4 w-4" />
            </button>

            <div className="lg:hidden">
              <Link to="/dashboard">
                <BrandLogo tone="dark" compact />
              </Link>
            </div>

            <div className="min-w-0">
              <div className="flex items-center gap-2">
                <h2 className="text-sm font-semibold text-slate-900 truncate">{pageTitle}</h2>
                <span className="hidden md:inline-flex items-center rounded-full bg-blue-50 border border-blue-200/80 px-2.5 py-0.5 text-[11px] font-semibold text-[#1D4ED8]">
                  FABRIVA · {user?.role}
                </span>
              </div>
              {greeting && (
                <p className="text-[11px] text-slate-500 truncate sm:hidden">{greeting}</p>
              )}
            </div>
          </div>

          {user && (
            <div className="flex items-center gap-3 shrink-0">
              <span className="hidden md:inline text-xs font-medium text-slate-500">
                {greeting}
              </span>
              <Link
                to="/profile"
                title="Open Profile & Security"
                className="flex items-center gap-2.5 rounded-xl border border-slate-200/80 bg-slate-50/70 hover:border-blue-300 hover:bg-blue-50/40 px-2.5 py-1 transition-all duration-150 group"
              >
                <InitialsBadge name={user.name} />
                <div className="text-left hidden sm:block">
                  <div className="text-xs font-semibold text-slate-900 leading-tight group-hover:text-[#1D4ED8]">
                    {user.name}
                  </div>
                  <div className="text-[10.5px] text-slate-500 leading-tight">{user.email}</div>
                </div>
                <ChevronRight className="hidden sm:block h-3.5 w-3.5 text-slate-400 group-hover:text-[#2563EB] transition-transform group-hover:translate-x-0.5" />
              </Link>
            </div>
          )}
        </header>

        <main className="flex-1 p-4 pb-24 lg:p-8 lg:pb-8 max-w-7xl w-full mx-auto animate-fade-up">
          <Outlet />
        </main>

        <nav className="lg:hidden fixed bottom-0 inset-x-0 z-30 border-t border-slate-200 bg-white/95 backdrop-blur-xs px-2 py-1.5 flex items-center justify-around gap-1">
          {mobileBottomItems.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  cn(
                    'flex-1 flex flex-col items-center justify-center rounded-lg py-1.5 text-[11px] font-medium transition-colors',
                    isActive ? 'text-[#2563EB] bg-blue-50/80' : 'text-slate-500 hover:text-slate-900',
                  )
                }
              >
                <Icon className="h-4 w-4 mb-0.5" />
                <span>{item.shortLabel}</span>
              </NavLink>
            );
          })}
        </nav>
      </div>
    </div>
  );
}
