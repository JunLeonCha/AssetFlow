import { formatDate } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { EmptyState, ErrorState, Spinner } from '../../shared/ui/primitives';
import { reservationApi } from './reservationApi';

/** Réservations à venir de l'utilisateur connecté. Le collaborateur les voit ici avant le retrait. */
export function MyReservations() {
  const { state, reload } = useAsyncResource('my-reservations', (signal) =>
    reservationApi.listMine({ status: 'ACTIVE', page: 1, pageSize: 20 }, signal),
  );

  return (
    <section aria-labelledby="my-reservations-title" className="space-y-3">
      <h2 id="my-reservations-title" className="text-lg font-semibold text-slate-900">
        Mes réservations à venir
      </h2>

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState title="Aucune réservation à venir." />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="overflow-x-auto rounded-lg bg-white shadow-sm ring-1 ring-slate-200">
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <caption className="sr-only">Mes réservations à venir</caption>
            <thead className="bg-slate-50 text-left text-slate-600">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">
                  Actif
                </th>
                <th scope="col" className="px-4 py-3 font-medium">
                  Du
                </th>
                <th scope="col" className="px-4 py-3 font-medium">
                  Au
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {state.data.items.map((reservation) => (
                <tr key={reservation.id}>
                  <td className="px-4 py-3">
                    <span className="font-mono">{reservation.assetInventoryCode}</span>
                    <span className="block text-slate-600">{reservation.assetName}</span>
                  </td>
                  <td className="px-4 py-3">{formatDate(reservation.startsOn)}</td>
                  <td className="px-4 py-3">{formatDate(reservation.endsOn)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
