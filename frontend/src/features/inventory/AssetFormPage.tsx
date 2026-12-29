import { Link, useNavigate } from 'react-router';
import { AssetForm } from './AssetForm';
import { assetApi } from './assetApi';
import type { AssetFormValues } from './assetValidation';

const EMPTY_VALUES: AssetFormValues = { inventoryCode: '', name: '', category: '', serialNumber: '' };

export function AssetFormPage() {
  const navigate = useNavigate();

  async function create(values: AssetFormValues) {
    const asset = await assetApi.create(values);
    navigate(`/inventaire/${asset.id}`, { state: { message: 'Actif créé.' } });
  }

  return (
    <section className="mx-auto max-w-3xl space-y-6">
      <nav aria-label="Fil d'Ariane" className="text-sm">
        <Link className="text-indigo-700 hover:underline" to="/inventaire">
          ← Inventaire
        </Link>
      </nav>

      <div className="rounded-lg bg-white p-6 shadow-sm ring-1 ring-slate-200">
        <h1 className="text-2xl font-semibold text-slate-900">Nouvel actif</h1>
        <p className="mt-1 text-sm text-slate-600">Chaque actif désigne une unité physique unique.</p>

        <div className="mt-6">
          <AssetForm
            initialValues={EMPTY_VALUES}
            submitLabel="Créer l'actif"
            onSubmit={create}
            onCancel={() => navigate('/inventaire')}
          />
        </div>
      </div>
    </section>
  );
}
