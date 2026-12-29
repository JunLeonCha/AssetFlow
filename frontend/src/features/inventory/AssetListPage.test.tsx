import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { jsonResponse, renderInApp } from '../../test/render';
import { AssetListPage } from './AssetListPage';

describe('AssetListPage', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('affiche un état vide explicite quand aucun actif ne correspond', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse({ items: [], page: 1, pageSize: 20, total: 0 }),
    );

    renderInApp(<AssetListPage />, { route: '/inventaire', path: '/inventaire' });

    expect(await screen.findByText('Aucun actif ne correspond à ces critères.')).toBeInTheDocument();
  });

  it('affiche l’erreur du serveur avec un bouton pour réessayer', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(
        jsonResponse(
          { error: { code: 'INTERNAL_ERROR', message: 'Une erreur inattendue est survenue.' } },
          500,
        ),
      )
      .mockResolvedValueOnce(jsonResponse({ items: [], page: 1, pageSize: 20, total: 0 }));

    renderInApp(<AssetListPage />, { route: '/inventaire', path: '/inventaire' });

    expect(await screen.findByRole('alert')).toHaveTextContent('Une erreur inattendue est survenue.');
    await userEvent.click(screen.getByRole('button', { name: 'Réessayer' }));

    expect(await screen.findByText('Aucun actif ne correspond à ces critères.')).toBeInTheDocument();
    expect(fetchSpy).toHaveBeenCalledTimes(2);
  });
});
