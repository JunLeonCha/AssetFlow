import { screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { anonymousAuth, jsonResponse, renderInApp } from '../../test/render';
import { AssetLabelPage } from './AssetLabelPage';

const ASSET = {
  id: 'asset-1',
  inventoryCode: 'PC-0001',
  name: 'Ordinateur portable',
  category: 'Informatique',
  serialNumber: 'LX14-0001',
  status: 'AVAILABLE',
  archivedAt: null,
  createdAt: '2026-10-01T09:00:00Z',
  currentLoan: null,
};

describe('AssetLabelPage', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('affiche le QR code de l’actif avec son code et son nom, prêts à imprimer', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse(ASSET));

    renderInApp(<AssetLabelPage />, {
      route: '/inventaire/asset-1/etiquette',
      path: '/inventaire/:assetId/etiquette',
      auth: anonymousAuth({ status: 'authenticated' }),
    });

    const image = await screen.findByRole('img', { name: "QR code de l'actif PC-0001" });
    expect(image).toHaveAttribute('src', '/api/v1/assets/asset-1/qr.svg');
    expect(screen.getByText('Ordinateur portable')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: "Imprimer l'étiquette" })).toBeInTheDocument();
  });
});
