import { useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { PAGE_SIZE, parsePage } from '../../shared/api/query';
import { formatDateTime } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { errorMessage } from '../../shared/errors';
import { Alert, Button, EmptyState, ErrorState, Pagination, Spinner } from '../../shared/ui/primitives';
import { notificationApi } from './notificationApi';
import { NOTIFICATION_KIND_LABELS } from './notificationLabels';

/** Centre de notifications : rappels, réservations et prêts qui concernent l'utilisateur connecté. */
export function NotificationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const unreadOnly = searchParams.get('statut') === 'non-lues';
  const page = parsePage(searchParams.get('page'));

  const { state, reload } = useAsyncResource(searchParams.toString(), (signal) =>
    notificationApi.list({ unread: unreadOnly, page, pageSize: PAGE_SIZE }, signal),
  );

  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  async function runAction(action: () => Promise<void>) {
    setBusy(true);
    setActionError(null);
    try {
      await action();
      reload();
    } catch (error) {
      setActionError(errorMessage(error));
    } finally {
      setBusy(false);
    }
  }

  function goToPage(target: number) {
    const next = new URLSearchParams(searchParams);
    next.set('page', String(target));
    setSearchParams(next);
  }

  return (
    <section className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Notifications</h1>
          <p className="text-sm text-slate-600">
            Ce qui vous concerne : prêts, réservations et retours attendus.
          </p>
        </div>
        <Button
          variant="secondary"
          disabled={busy}
          onClick={() => runAction(() => notificationApi.markAllRead())}
        >
          Tout marquer comme lu
        </Button>
      </header>

      <nav aria-label="Filtrer les notifications" className="flex gap-2">
        <Link
          to="/notifications?statut=non-lues"
          aria-current={unreadOnly ? 'page' : undefined}
          className={`rounded-full px-3 py-1 text-sm font-medium ${unreadOnly ? 'bg-indigo-600 text-white' : 'bg-white text-slate-700 ring-1 ring-inset ring-slate-300'}`}
        >
          Non lues
        </Link>
        <Link
          to="/notifications"
          aria-current={unreadOnly ? undefined : 'page'}
          className={`rounded-full px-3 py-1 text-sm font-medium ${unreadOnly ? 'bg-white text-slate-700 ring-1 ring-inset ring-slate-300' : 'bg-indigo-600 text-white'}`}
        >
          Toutes
        </Link>
      </nav>

      {actionError && <Alert tone="error">{actionError}</Alert>}

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState
          title={unreadOnly ? 'Aucune notification non lue.' : 'Aucune notification pour l’instant.'}
        />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="space-y-4">
          <ul className="divide-y divide-slate-200 overflow-hidden rounded-lg bg-white shadow-sm ring-1 ring-slate-200">
            {state.data.items.map((notification) => (
              <li
                key={notification.id}
                className="flex flex-wrap items-start justify-between gap-4 px-4 py-4"
              >
                <div className="space-y-1">
                  <p className="text-xs font-medium uppercase tracking-wide text-indigo-700">
                    {NOTIFICATION_KIND_LABELS[notification.kind]} · {formatDateTime(notification.createdAt)}
                  </p>
                  <p className={notification.readAt ? 'text-slate-600' : 'font-medium text-slate-900'}>
                    {notification.message}
                  </p>
                </div>
                {notification.readAt ? (
                  <span className="text-xs text-slate-500">Lue</span>
                ) : (
                  <Button
                    variant="ghost"
                    disabled={busy}
                    onClick={() => runAction(() => notificationApi.markRead(notification.id))}
                  >
                    Marquer comme lue
                  </Button>
                )}
              </li>
            ))}
          </ul>
          <Pagination
            page={state.data.page}
            pageSize={state.data.pageSize}
            total={state.data.total}
            onPageChange={goToPage}
          />
        </div>
      )}
    </section>
  );
}
