import { Navigate, Outlet, useLocation } from 'react-router';
import type { Role } from '../shared/api/types';
import { hasRole } from '../shared/roles';
import { Spinner } from '../shared/ui/primitives';
import { useAuth } from '../features/auth/authStore';

/** Laisse passer les utilisateurs connectés ; les autres partent sur la connexion, puis reviennent ici. */
export function RequireAuth() {
  const { status } = useAuth();
  const location = useLocation();

  if (status === 'loading') {
    return (
      <div className="flex min-h-screen items-center justify-center">
        <Spinner />
      </div>
    );
  }

  if (status === 'anonymous') {
    return <Navigate to="/connexion" replace state={{ from: `${location.pathname}${location.search}` }} />;
  }

  return <Outlet />;
}

/** Restreint une section à un rôle minimal. La vérification réelle reste côté API. */
export function RequireRole({ minimum }: { minimum: Role }) {
  const { profile } = useAuth();

  if (!profile || !hasRole(profile.role, minimum)) {
    return <Navigate to="/" replace />;
  }

  return <Outlet />;
}
