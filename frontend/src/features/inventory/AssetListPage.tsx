import type { FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';
import { PAGE_SIZE, parsePage } from '../../shared/api/query';
import type { AssetStatus } from '../../shared/api/types';
import { ASSET_STATUS_LABELS, formatDate } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import {
  AssetStatusBadge,
  Button,
  EmptyState,
  ErrorState,
  Pagination,
  SelectField,
  Spinner,
  TextField,
} from '../../shared/ui/primitives';
import { assetApi } from './assetApi';

const STATUS_VALUES: ReadonlyArray<AssetStatus> = ['AVAILABLE', 'LOANED', 'ARCHIVED'];

function parseStatus(raw: string | null): AssetStatus | '' {
  return STATUS_VALUES.find((status) => status === raw) ?? '';
}

export function AssetListPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const search = searchParams.get('q') ?? '';
  const status = parseStatus(searchParams.get('statut'));
  const category = searchParams.get('categorie') ?? '';
  const page = parsePage(searchParams.get('page'));

  const { state, reload } = useAsyncResource(searchParams.toString(), (signal) =>
    assetApi.list({ search, status, category, page, pageSize: PAGE_SIZE }, signal),
  );

  function applyFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const next = new URLSearchParams();

    const q = String(form.get('q') ?? '').trim();
    const statut = String(form.get('statut') ?? '');
    const categorie = String(form.get('categorie') ?? '').trim();
    if (q) next.set('q', q);
    if (statut) next.set('statut', statut);
    if (categorie) next.set('categorie', categorie);

    setSearchParams(next);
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
          <h1 className="text-2xl font-semibold text-slate-900">Inventaire</h1>
          <p className="text-sm text-slate-600">Tous les matériels identifiés de votre espace.</p>
        </div>
        <Link
          to="/inventaire/nouveau"
          className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white shadow-sm hover:bg-indigo-500"
        >
          Nouvel actif
        </Link>
      </header>

      <form
        role="search"
        className="grid gap-4 rounded-lg bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:grid-cols-4"
        onSubmit={applyFilters}
      >
        <TextField
          label="Rechercher"
          name="q"
          defaultValue={search}
          placeholder="Nom, code, détenteur…"
          className="sm:col-span-2"
        />
        <SelectField label="Statut" name="statut" defaultValue={status}>
          <option value="">Tous</option>
          {STATUS_VALUES.map((value) => (
            <option key={value} value={value}>
              {ASSET_STATUS_LABELS[value]}
            </option>
          ))}
        </SelectField>
        <TextField label="Catégorie" name="categorie" defaultValue={category} />
        <div className="sm:col-span-4 flex justify-end">
          <Button type="submit" variant="secondary">
            Appliquer les filtres
          </Button>
        </div>
      </form>

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState
          title="Aucun actif ne correspond à ces critères."
          description="Modifiez les filtres ou ajoutez un premier matériel à l'inventaire."
          action={
            <Link className="font-medium text-indigo-700 hover:underline" to="/inventaire/nouveau">
              Ajouter un actif
            </Link>
          }
        />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="space-y-4">
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm ring-1 ring-slate-200">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <caption className="sr-only">Liste des actifs de l'inventaire</caption>
              <thead className="bg-slate-50 text-left text-slate-600">
                <tr>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Code
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Nom
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Catégorie
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Statut
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Détenteur
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Échéance
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {state.data.items.map((asset) => (
                  <tr key={asset.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 font-mono">
                      <Link className="text-indigo-700 hover:underline" to={`/inventaire/${asset.id}`}>
                        {asset.inventoryCode}
                      </Link>
                    </td>
                    <td className="px-4 py-3">{asset.name}</td>
                    <td className="px-4 py-3 text-slate-600">{asset.category ?? '—'}</td>
                    <td className="px-4 py-3">
                      <AssetStatusBadge status={asset.status} />
                    </td>
                    <td className="px-4 py-3">{asset.currentLoan?.borrowerName ?? '—'}</td>
                    <td className="px-4 py-3">
                      {asset.currentLoan ? (
                        <span className={asset.currentLoan.isOverdue ? 'font-medium text-rose-700' : ''}>
                          {formatDate(asset.currentLoan.dueAt)}
                          {asset.currentLoan.isOverdue && ' (en retard)'}
                        </span>
                      ) : (
                        '—'
                      )}
                    </td>
                  </tr>
                ))}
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
    </section>
  );
}
