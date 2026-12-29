import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';
import { PAGE_SIZE, parsePage } from '../../shared/api/query';
import { ApiError } from '../../shared/api/client';
import type { Reservation, ReservationStatusFilter } from '../../shared/api/types';
import { errorMessage } from '../../shared/errors';
import { formatDate, toDateInputValue } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog';
import {
  Alert,
  Badge,
  Button,
  EmptyState,
  ErrorState,
  Pagination,
  SelectField,
  Spinner,
  TextField,
} from '../../shared/ui/primitives';
import { flattenFieldErrors, type FieldErrors } from '../../shared/validation';
import { assetApi } from '../inventory/assetApi';
import { membersApi } from '../members/membersApi';
import { reservationApi } from './reservationApi';
import { validateReservation, type ReservationFormValues } from './reservationValidation';

const STATUS_TABS: ReadonlyArray<{ value: ReservationStatusFilter; label: string }> = [
  { value: 'ACTIVE', label: 'À venir ou en cours' },
  { value: 'EXPIRED', label: 'Terminées' },
  { value: 'FULFILLED', label: 'Honorées' },
  { value: 'CANCELLED', label: 'Annulées' },
  { value: 'ALL', label: 'Toutes' },
];

const STATUS_VALUES: ReadonlyArray<ReservationStatusFilter> = [
  'ALL',
  'ACTIVE',
  'EXPIRED',
  'FULFILLED',
  'CANCELLED',
];

function parseStatusFilter(raw: string | null): ReservationStatusFilter {
  return STATUS_VALUES.find((value) => value === raw) ?? 'ACTIVE';
}

const STATUS_BADGE: Record<
  Reservation['status'],
  { label: string; tone: 'indigo' | 'slate' | 'green' | 'rose' }
> = {
  ACTIVE: { label: 'Active', tone: 'indigo' },
  EXPIRED: { label: 'Terminée', tone: 'slate' },
  FULFILLED: { label: 'Honorée', tone: 'green' },
  CANCELLED: { label: 'Annulée', tone: 'rose' },
};

/** Réservations d'actifs pour une période à venir. Réservé aux gestionnaires. */
export function ReservationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const filter = parseStatusFilter(searchParams.get('statut'));
  const page = parsePage(searchParams.get('page'));

  const { state, reload } = useAsyncResource(searchParams.toString(), (signal) =>
    reservationApi.list({ status: filter, page, pageSize: PAGE_SIZE }, signal),
  );

  const [pendingCancel, setPendingCancel] = useState<Reservation | null>(null);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  async function confirmCancel() {
    if (!pendingCancel || busy) {
      return;
    }

    setBusy(true);
    setActionError(null);
    try {
      await reservationApi.cancel(pendingCancel.id);
      setNotice(
        `Réservation de ${pendingCancel.assetInventoryCode} annulée. Le collaborateur en est informé.`,
      );
      reload();
    } catch (error) {
      setActionError(errorMessage(error));
    } finally {
      setPendingCancel(null);
      setBusy(false);
    }
  }

  function goToPage(target: number) {
    const next = new URLSearchParams(searchParams);
    next.set('page', String(target));
    setSearchParams(next);
  }

  return (
    <section className="space-y-8">
      <header className="space-y-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Réservations</h1>
          <p className="text-sm text-slate-600">
            Réservez un matériel pour une période à venir. Un actif ne peut pas être réservé deux fois sur des
            dates qui se chevauchent.
          </p>
        </div>
        <ReservationForm
          onCreated={(message) => {
            setNotice(message);
            reload();
          }}
        />
      </header>

      {notice && <Alert tone="success">{notice}</Alert>}
      {actionError && <Alert tone="error">{actionError}</Alert>}

      <nav aria-label="Filtrer par état" className="flex flex-wrap gap-2">
        {STATUS_TABS.map((tab) => {
          const isActive = tab.value === filter;
          return (
            <Link
              key={tab.value}
              to={`/reservations?statut=${tab.value}`}
              aria-current={isActive ? 'page' : undefined}
              className={`rounded-full px-3 py-1 text-sm font-medium ${
                isActive
                  ? 'bg-indigo-600 text-white'
                  : 'bg-white text-slate-700 ring-1 ring-inset ring-slate-300 hover:bg-slate-50'
              }`}
            >
              {tab.label}
            </Link>
          );
        })}
      </nav>

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState title="Aucune réservation dans cette catégorie." />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="space-y-4">
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm ring-1 ring-slate-200">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <caption className="sr-only">Liste des réservations</caption>
              <thead className="bg-slate-50 text-left text-slate-600">
                <tr>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Actif
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Collaborateur
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Du
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Au
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Statut
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    <span className="sr-only">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {state.data.items.map((reservation) => {
                  const badge = STATUS_BADGE[reservation.status];
                  return (
                    <tr key={reservation.id} className="hover:bg-slate-50">
                      <td className="px-4 py-3">
                        <span className="font-mono">{reservation.assetInventoryCode}</span>
                        <span className="block text-slate-600">{reservation.assetName}</span>
                      </td>
                      <td className="px-4 py-3">{reservation.borrowerName}</td>
                      <td className="px-4 py-3">{formatDate(reservation.startsOn)}</td>
                      <td className="px-4 py-3">{formatDate(reservation.endsOn)}</td>
                      <td className="px-4 py-3">
                        <Badge tone={badge.tone}>{badge.label}</Badge>
                      </td>
                      <td className="space-x-3 whitespace-nowrap px-4 py-3 text-right">
                        {reservation.status === 'ACTIVE' && (
                          <>
                            <Link
                              className="font-medium text-indigo-700 hover:underline"
                              to={`/prets/nouveau?assetId=${reservation.assetId}&borrowerId=${reservation.borrowerId}&reservationId=${reservation.id}`}
                            >
                              Prêter maintenant
                            </Link>
                            <Button variant="secondary" onClick={() => setPendingCancel(reservation)}>
                              Annuler
                            </Button>
                          </>
                        )}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
          <Pagination
            page={state.data.page}
            pageSize={state.data.pageSize}
            total={state.data.total}
            onPageChange={goToPage}
          />
        </div>
      )}

      <ConfirmDialog
        open={pendingCancel !== null}
        title="Annuler cette réservation ?"
        description={
          pendingCancel
            ? `La réservation de ${pendingCancel.assetInventoryCode} pour ${pendingCancel.borrowerName} sera annulée. L'historique reste consultable.`
            : ''
        }
        confirmLabel="Annuler la réservation"
        busy={busy}
        onConfirm={confirmCancel}
        onCancel={() => setPendingCancel(null)}
      />
    </section>
  );
}

function ReservationForm({ onCreated }: { onCreated: (message: string) => void }) {
  const [searchParams] = useSearchParams();
  const today = toDateInputValue(new Date());
  const [values, setValues] = useState<ReservationFormValues>(() => ({
    assetId: searchParams.get('assetId') ?? '',
    borrowerId: '',
    startsOn: today,
    endsOn: today,
  }));
  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const options = useAsyncResource('reservation-options', (signal) =>
    Promise.all([
      assetApi.list({ page: 1, pageSize: 100 }, signal),
      membersApi.list({ page: 1, pageSize: 100 }, signal),
    ]),
  );

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) {
      return;
    }

    const validation = validateReservation(values, today);
    setErrors(validation);
    setFormError(null);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setBusy(true);
    try {
      const reservation = await reservationApi.create(values);
      setValues((current) => ({ ...current, borrowerId: '' }));
      onCreated(`Réservation de ${reservation.assetInventoryCode} créée pour ${reservation.borrowerName}.`);
    } catch (error) {
      if (error instanceof ApiError && error.fields) {
        setErrors(flattenFieldErrors(error.fields));
      }
      setFormError(errorMessage(error));
    } finally {
      setBusy(false);
    }
  }

  if (options.state.status === 'loading') {
    return <Spinner />;
  }

  if (options.state.status === 'error') {
    return <ErrorState error={options.state.error} onRetry={options.reload} />;
  }

  const [assetPage, memberPage] = options.state.data;
  const assets = assetPage.items.filter((asset) => asset.status !== 'ARCHIVED');

  return (
    <form
      className="grid gap-4 rounded-lg bg-white p-6 shadow-sm ring-1 ring-slate-200 sm:grid-cols-2"
      noValidate
      onSubmit={handleSubmit}
    >
      <h2 className="text-lg font-semibold text-slate-900 sm:col-span-2">Nouvelle réservation</h2>
      {formError && (
        <div className="sm:col-span-2">
          <Alert tone="error">{formError}</Alert>
        </div>
      )}

      <SelectField
        label="Actif"
        name="assetId"
        required
        value={values.assetId}
        error={errors.assetId}
        onChange={(event) => setValues({ ...values, assetId: event.target.value })}
      >
        <option value="">Choisir un actif</option>
        {assets.map((asset) => (
          <option key={asset.id} value={asset.id}>
            {asset.inventoryCode} — {asset.name}
          </option>
        ))}
      </SelectField>

      <SelectField
        label="Collaborateur"
        name="borrowerId"
        required
        value={values.borrowerId}
        error={errors.borrowerId}
        onChange={(event) => setValues({ ...values, borrowerId: event.target.value })}
      >
        <option value="">Choisir un collaborateur</option>
        {memberPage.items.map((member) => (
          <option key={member.userId} value={member.userId}>
            {member.displayName} ({member.email})
          </option>
        ))}
      </SelectField>

      <TextField
        label="Du"
        name="startsOn"
        type="date"
        required
        min={today}
        value={values.startsOn}
        error={errors.startsOn}
        onChange={(event) => setValues({ ...values, startsOn: event.target.value })}
      />
      <TextField
        label="Au"
        name="endsOn"
        type="date"
        required
        min={values.startsOn || today}
        value={values.endsOn}
        error={errors.endsOn}
        onChange={(event) => setValues({ ...values, endsOn: event.target.value })}
      />

      <div className="flex justify-end sm:col-span-2">
        <Button type="submit" loading={busy}>
          Réserver
        </Button>
      </div>
    </form>
  );
}
