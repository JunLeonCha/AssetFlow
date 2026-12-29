import { Link, NavLink, Outlet, useNavigate } from 'react-router';
import { useAuth } from '../features/auth/authStore';
import { hasRole } from '../shared/roles';
import { ROLE_LABELS } from '../shared/format';
import { Button } from '../shared/ui/primitives';
import { NotificationBell } from '../features/notifications/NotificationBell';

const NAV_ITEMS = [
  { to: '/inventaire', label: 'Inventaire', minimum: 'MANAGER' as const },
  { to: '/prets', label: 'Prêts et retards', minimum: 'MANAGER' as const },
  { to: '/reservations', label: 'Réservations', minimum: 'MANAGER' as const },
  { to: '/mes-emprunts', label: 'Mes emprunts', minimum: 'MEMBER' as const },
  { to: '/collaborateurs', label: 'Collaborateurs', minimum: 'ADMIN' as const },
];

export function AppLayout() {
  const { profile, signOut } = useAuth();
  const navigate = useNavigate();

  async function handleSignOut() {
    await signOut();
    navigate('/connexion', { replace: true });
  }

  return (
    <div className="min-h-screen">
      <a
        href="#contenu"
        className="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-4 focus:z-50 focus:rounded-md focus:bg-white focus:px-3 focus:py-2"
      >
        Aller au contenu
      </a>

      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-4 py-3">
          <div className="flex flex-wrap items-center gap-6">
            <Link to="/" className="text-lg font-bold text-indigo-700">
              AssetFlow
            </Link>
            <nav aria-label="Navigation principale" className="flex flex-wrap gap-4 text-sm">
              {NAV_ITEMS.filter((item) => profile && hasRole(profile.role, item.minimum)).map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  className={({ isActive }) =>
                    isActive ? 'font-semibold text-indigo-700' : 'text-slate-600 hover:text-slate-900'
                  }
                >
                  {item.label}
                </NavLink>
              ))}
            </nav>
          </div>

          <div className="flex items-center gap-4 text-sm">
            {profile && (
              <div className="text-right">
                <p className="font-medium text-slate-900">{profile.displayName}</p>
                <p className="text-xs text-slate-500">
                  {ROLE_LABELS[profile.role]} · {profile.organizationName}
                </p>
              </div>
            )}
            <NotificationBell />
            <Button variant="secondary" onClick={handleSignOut}>
              Se déconnecter
            </Button>
          </div>
        </div>
      </header>

      <main id="contenu" className="mx-auto max-w-6xl px-4 py-8">
        <Outlet />
      </main>
    </div>
  );
}
