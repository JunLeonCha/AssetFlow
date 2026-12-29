import { useState } from 'react';
import { Link, useLocation, useParams } from 'react-router';
import { ASSET_STATUS_LABELS, formatDate, formatDateTime } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { readStateMessage } from '../../shared/navigation';
import { ConfirmDialog } from '../../shared/ui/ConfirmDialog';
import { errorMessage } from '../../shared/errors';
import { Alert, AssetStatusBadge, Button, EmptyState, ErrorState, Spinner } from '../../shared/ui/primitives';
import { lendingApi } from '../lending/lendingApi';
import { LoanTable } from '../lending/LoanTable';
import { AssetForm } from './AssetForm';
import { assetApi } from './assetApi';
import type { AssetFormValues } from './assetValidation';

type PendingAction = { kind: 'archive' } | { kind: 'return'; loanId: string; borrowerName: string } | null;

export function AssetDetailPage() {
  const { assetId = '' } = useParams();
  const location = useLocation();
  const [notice, setNotice] = useState<string | undefined>(readStateMessage(location.state));
  const [editing, setEditing] = useState(false);
  const [pending, setPending] = useState<PendingAction>(null);
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const asset = useAsyncResource(`asset:${assetId}`, (signal) => assetApi.get(assetId, signal));
  const history = useAsyncResource(`history:${assetId}`, (signal) =>
    lendingApi.list({ status: 'ALL', assetId, page: 1, pageSize: 50 }, signal),
  );

  function reloadAll() {
    asset.reload();
    history.reload();
  }

  async function confirmPendingAction() {
    if (!pending || busy) {
      return;
    }

    setBusy(true);
    setActionError(null);
    try {
      if (pending.kind === 'archive') {
        await assetApi.archive(assetId);
        setNotice('Actif archivé. Il ne pourra plus être prêté.');
      } else {
        await lendingApi.returnLoan(pending.loanId);
        setNotice('Retour enregistré. L’actif est de nouveau disponible.');
      }
      reloadAll();
    } catch (error) {
      setActionError(errorMessage(error));
    } finally {
      setPending(null);
      setBusy(false);
    }
  }

  async function saveChanges(values: AssetFormValues) {
    await assetApi.update(assetId, values);
    setEditing(false);
    setNotice('Actif mis à jour.');
    reloadAll();
  }

  if (asset.state.status === 'loading') {
    return <Spinner />;
  }

  if (asset.state.status === 'error') {
    return <ErrorState error={asset.state.error} onRetry={asset.reload} />;
  }

  const item = asset.state.data;
  const isArchived = item.status === 'ARCHIVED';
  const activeLoan = item.currentLoan;

  return (
    <section className="space-y-6">
      <nav aria-label="Fil d'Ariane" className="text-sm">
        <Link className="text-indigo-700 hover:underline" to="/inventaire">
          ← Inventaire
        </Link>
      </nav>

      {notice && <Alert tone="success">{notice}</Alert>}
      {actionError && <Alert tone="error">{actionError}</Alert>}

      <div className="rounded-lg bg-white p-6 shadow-sm ring-1 ring-slate-200">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <p className="font-mono text-sm text-slate-500">{item.inventoryCode}</p>
            <h1 className="text-2xl font-semibold text-slate-900">{item.name}</h1>
          </div>
          <AssetStatusBadge status={item.status} />
        </div>

        <dl className="mt-6 grid gap-4 text-sm sm:grid-cols-2">
          <div>
            <dt className="text-slate-500">Catégorie</dt>
            <dd className="font-medium text-slate-900">{item.category ?? '—'}</dd>
          </div>
          <div>
            <dt className="text-slate-500">Numéro de série</dt>
            <dd className="font-medium text-slate-900">{item.serialNumber ?? '—'}</dd>
          </div>
          <div>
            <dt className="text-slate-500">Ajouté le</dt>
            <dd className="font-medium text-slate-900">{formatDate(item.createdAt)}</dd>
          </div>
          <div>
            <dt className="text-slate-500">État</dt>
            <dd className="font-medium text-slate-900">{ASSET_STATUS_LABELS[item.status]}</dd>
          </div>
        </dl>

        {activeLoan && (
          <div
            className={`mt-6 rounded-md p-4 text-sm ${activeLoan.isOverdue ? 'bg-rose-50 text-rose-800' : 'bg-indigo-50 text-indigo-800'}`}
          >
            Emprunté par <strong>{activeLoan.borrowerName}</strong> depuis le{' '}
            {formatDateTime(activeLoan.checkedOutAt)}.
            {activeLoan.dueAt
              ? ` Échéance : ${formatDate(activeLoan.dueAt)}${activeLoan.isOverdue ? ' — en retard.' : '.'}`
              : ' Sans échéance.'}
          </div>
        )}

        <div className="mt-6 flex flex-wrap gap-3">
          {item.status === 'AVAILABLE' && (
            <Link
              to={`/prets/nouveau?assetId=${item.id}`}
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white shadow-sm hover:bg-indigo-500"
            >
              Prêter
            </Link>
          )}
          {activeLoan && (
            <Button
              onClick={() =>
                setPending({
                  kind: 'return',
                  loanId: activeLoan.loanId,
                  borrowerName: activeLoan.borrowerName,
                })
              }
            >
              Enregistrer le retour
            </Button>
          )}
          {!isArchived && (
            <Link
              to={`/reservations?assetId=${item.id}`}
              className="rounded-md px-4 py-2 text-sm font-medium text-indigo-700 ring-1 ring-inset ring-indigo-300 hover:bg-indigo-50"
            >
              Réserver
            </Link>
          )}
          <Link
            to={`/inventaire/${item.id}/etiquette`}
            className="rounded-md px-4 py-2 text-sm font-medium text-slate-700 ring-1 ring-inset ring-slate-300 hover:bg-slate-50"
          >
            Étiquette
          </Link>
          {!isArchived && !editing && (
            <Button variant="secondary" onClick={() => setEditing(true)}>
              Modifier
            </Button>
          )}
          {item.status === 'AVAILABLE' && (
            <Button variant="danger" onClick={() => setPending({ kind: 'archive' })}>
              Archiver
            </Button>
          )}
        </div>

        {editing && (
          <div className="mt-8 border-t border-slate-200 pt-6">
            <h2 className="mb-4 text-lg font-semibold text-slate-900">Modifier l'actif</h2>
            <AssetForm
              initialValues={{
                inventoryCode: item.inventoryCode,
                name: item.name,
                category: item.category ?? '',
                serialNumber: item.serialNumber ?? '',
              }}
              submitLabel="Enregistrer les modifications"
              onSubmit={saveChanges}
              onCancel={() => setEditing(false)}
            />
          </div>
        )}
      </div>

      <div className="space-y-3">
        <h2 className="text-lg font-semibold text-slate-900">Historique des emprunts</h2>
        {history.state.status === 'loading' && <Spinner />}
        {history.state.status === 'error' && (
          <ErrorState error={history.state.error} onRetry={history.reload} />
        )}
        {history.state.status === 'ready' && history.state.data.total === 0 && (
          <EmptyState title="Aucun emprunt enregistré pour cet actif." />
        )}
        {history.state.status === 'ready' && history.state.data.total > 0 && (
          <LoanTable loans={history.state.data.items} showBorrower />
        )}
      </div>

      <ConfirmDialog
        open={pending?.kind === 'archive'}
        title="Archiver cet actif ?"
        description="Un actif archivé ne peut plus être prêté. L'historique reste consultable."
        confirmLabel="Archiver"
        busy={busy}
        onConfirm={confirmPendingAction}
        onCancel={() => setPending(null)}
      />
      <ConfirmDialog
        open={pending?.kind === 'return'}
        title="Enregistrer le retour ?"
        description={
          pending?.kind === 'return'
            ? `L'actif sera de nouveau disponible et l'emprunt de ${pending.borrowerName} sera clôturé.`
            : ''
        }
        confirmLabel="Enregistrer le retour"
        busy={busy}
        onConfirm={confirmPendingAction}
        onCancel={() => setPending(null)}
      />
    </section>
  );
}
