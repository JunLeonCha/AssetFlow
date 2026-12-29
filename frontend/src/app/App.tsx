import { Navigate, Route, Routes } from 'react-router';
import { LoginPage } from '../features/auth/LoginPage';
import { RegisterPage } from '../features/auth/RegisterPage';
import { useAuth } from '../features/auth/authStore';
import { AssetDetailPage } from '../features/inventory/AssetDetailPage';
import { AssetFormPage } from '../features/inventory/AssetFormPage';
import { AssetListPage } from '../features/inventory/AssetListPage';
import { LendingFormPage } from '../features/lending/LendingFormPage';
import { LoansPage } from '../features/lending/LoansPage';
import { MyLoansPage } from '../features/lending/MyLoansPage';
import { MembersPage } from '../features/members/MembersPage';
import { ReservationsPage } from '../features/reservations/ReservationsPage';
import { AssetLabelPage } from '../features/inventory/AssetLabelPage';
import { NotificationsPage } from '../features/notifications/NotificationsPage';
import { Alert } from '../shared/ui/primitives';
import { RequireAuth, RequireRole } from './guards';
import { AppLayout } from './AppLayout';

export function App() {
  return (
    <Routes>
      <Route path="/connexion" element={<LoginPage />} />
      <Route path="/inscription" element={<RegisterPage />} />

      <Route element={<RequireAuth />}>
        <Route element={<AppLayout />}>
          <Route index element={<HomeRedirect />} />

          <Route element={<RequireRole minimum="MANAGER" />}>
            <Route path="/inventaire" element={<AssetListPage />} />
            <Route path="/inventaire/nouveau" element={<AssetFormPage />} />
            <Route path="/inventaire/:assetId" element={<AssetDetailPage />} />
            <Route path="/prets" element={<LoansPage />} />
            <Route path="/prets/nouveau" element={<LendingFormPage />} />
            <Route path="/reservations" element={<ReservationsPage />} />
            <Route path="/inventaire/:assetId/etiquette" element={<AssetLabelPage />} />
          </Route>

          <Route path="/mes-emprunts" element={<MyLoansPage />} />
          <Route path="/notifications" element={<NotificationsPage />} />

          <Route element={<RequireRole minimum="ADMIN" />}>
            <Route path="/collaborateurs" element={<MembersPage />} />
          </Route>

          <Route
            path="*"
            element={
              <Alert tone="error">
                Cette page n'existe pas. Utilisez la navigation pour revenir à l'essentiel.
              </Alert>
            }
          />
        </Route>
      </Route>
    </Routes>
  );
}

function HomeRedirect() {
  const { profile } = useAuth();

  return <Navigate to={profile?.role === 'MEMBER' ? '/mes-emprunts' : '/inventaire'} replace />;
}
