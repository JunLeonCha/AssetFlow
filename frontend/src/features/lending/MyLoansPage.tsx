import { useSearchParams } from 'react-router';
import { PAGE_SIZE, parsePage } from '../../shared/api/query';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { EmptyState, ErrorState, Pagination, Spinner } from '../../shared/ui/primitives';
import { lendingApi } from './lendingApi';
import { MyReservations } from '../reservations/MyReservations';
import { LoanStatusTabs, LoanTable } from './LoanTable';
import { parseLoanFilter } from './loanFilters';

/** Les équipements prêtés à l'utilisateur connecté. Visible par tous les rôles. */
export function MyLoansPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const filter = parseLoanFilter(searchParams.get('statut'));
  const page = parsePage(searchParams.get('page'));

  const { state, reload } = useAsyncResource(searchParams.toString(), (signal) =>
    lendingApi.listMine({ status: filter, page, pageSize: PAGE_SIZE }, signal),
  );

  function goToPage(target: number) {
    const next = new URLSearchParams(searchParams);
    next.set('page', String(target));
    setSearchParams(next);
  }

  return (
    <section className="space-y-6">
      <header className="space-y-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Mes emprunts</h1>
          <p className="text-sm text-slate-600">Les équipements qui vous sont prêtés, et leur échéance.</p>
        </div>
        <LoanStatusTabs basePath="/mes-emprunts" active={filter} />
      </header>

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState title="Aucun équipement ne vous est prêté dans cette catégorie." />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="space-y-4">
          <LoanTable loans={state.data.items} />
          <Pagination
            page={state.data.page}
            pageSize={state.data.pageSize}
            total={state.data.total}
            onPageChange={goToPage}
          />
        </div>
      )}
      <MyReservations />
    </section>
  );
}
