import { Link, useParams } from 'react-router';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { Button, ErrorState, Spinner } from '../../shared/ui/primitives';
import { assetApi } from './assetApi';

/**
 * Étiquette imprimable d'un actif : QR code vers sa fiche, code d'inventaire et nom.
 * Seule la mise en page d'impression est dans la feuille : l'écran de contrôle est masqué à l'impression.
 */
export function AssetLabelPage() {
  const { assetId = '' } = useParams();
  const asset = useAsyncResource(`label:${assetId}`, (signal) => assetApi.get(assetId, signal));

  if (asset.state.status === 'loading') {
    return <Spinner />;
  }

  if (asset.state.status === 'error') {
    return <ErrorState error={asset.state.error} onRetry={asset.reload} />;
  }

  const item = asset.state.data;

  return (
    <section className="mx-auto max-w-md space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3 print:hidden">
        <Link className="text-sm text-indigo-700 hover:underline" to={`/inventaire/${item.id}`}>
          ← Fiche de l'actif
        </Link>
        <Button onClick={() => window.print()}>Imprimer l'étiquette</Button>
      </div>

      <article className="mx-auto flex w-72 flex-col items-center gap-3 rounded-lg border-2 border-slate-900 bg-white p-4 text-center print:border-black">
        <img
          src={`/api/v1/assets/${item.id}/qr.svg`}
          alt={`QR code de l'actif ${item.inventoryCode}`}
          width={200}
          height={200}
        />
        <p className="font-mono text-lg font-bold text-slate-900">{item.inventoryCode}</p>
        <p className="text-sm text-slate-700">{item.name}</p>
        {item.serialNumber && <p className="font-mono text-xs text-slate-500">S/N {item.serialNumber}</p>}
      </article>
    </section>
  );
}
