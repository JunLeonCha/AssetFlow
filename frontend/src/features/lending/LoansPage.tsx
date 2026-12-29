import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { PAGE_SIZE, parsePage } from '../../shared/api/query';
import type { Loan } from '../../shared/api/types';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog';
import { errorMessage } from '../../shared/errors';
import { Alert, Button, EmptyState, ErrorState, Pagination, Spinner } from '../../shared/ui/primitives';
import { lendingApi } from './lendingApi';
import { LoanStatusTabs, LoanTable } from './LoanTable';
import { parseLoanFilter } from './loanFilters';

/** Suivi des prêts pour les gestionnaires : vue des retards, des prêts en cours et de l'historique. */
export function LoansPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const filter = parseLoanFilter(searchParams.get('statut'));
  const page = parsePage(searchParams.get('page'));

  const { state, reload } = useAsyncResource(searchParams.toString(), (signal) =>
    lendingApi.list({ status: filter, page, pageSize: PAGE_SIZE }, signal),
  );

  const [pendingReturn, setPendingReturn] = useState<Loan | null>(null);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  async function confirmReturn() {
    if (!pendingReturn || busy) {
      return;
    }

    setBusy(true);
    setActionError(null);
    try {
      await lendingApi.returnLoan(pendingReturn.id);
      setNotice(`Retour de ${pendingReturn.assetInventoryCode} enregistré.`);
      reload();
    } catch (error) {
      setActionError(errorMessage(error));
    } finally {
      setPendingReturn(null);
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
      <header className="space-y-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Prêts et retards</h1>
          <p className="text-sm text-slate-600">
            Un emprunt est en retard lorsque son échéance est dépassée et qu'il n'est pas rendu.
          </p>
        </div>
        <LoanStatusTabs basePath="/prets" active={filter} />
      </header>

      {notice && <Alert tone="success">{notice}</Alert>}
      {actionError && <Alert tone="error">{actionError}</Alert>}

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState title="Aucun prêt dans cette catégorie." />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="space-y-4">
          <LoanTable
            loans={state.data.items}
            showBorrower
            renderActions={(loan) =>
              loan.returnedAt === null ? (
                <Button variant="secondary" onClick={() => setPendingReturn(loan)}>
                  Enregistrer le retour
                </Button>
              ) : null
            }
          />
          <Pagination
            page={state.data.page}
            pageSize={state.data.pageSize}
            total={state.data.total}
            onPageChange={goToPage}
          />
        </div>
      )}

      <ConfirmDialog
        open={pendingReturn !== null}
        title="Enregistrer le retour ?"
        description={
          pendingReturn
            ? `${pendingReturn.assetInventoryCode} redeviendra disponible. L'emprunt reste consultable dans l'historique.`
            : ''
        }
        confirmLabel="Enregistrer le retour"
        busy={busy}
        onConfirm={confirmReturn}
        onCancel={() => setPendingReturn(null)}
      />
    </section>
  );
}
