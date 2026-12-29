import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { anonymousAuth, jsonResponse, renderInApp } from '../../test/render';
import { LendingFormPage } from './LendingFormPage';

const ASSET_PAGE = {
  items: [
    {
      id: 'asset-1',
      inventoryCode: 'PC-0001',
      name: 'Ordinateur portable',
      category: null,
      serialNumber: null,
      status: 'AVAILABLE',
      archivedAt: null,
      createdAt: '2026-10-01T09:00:00Z',
      currentLoan: null,
    },
  ],
  page: 1,
  pageSize: 100,
  total: 1,
};

const MEMBER_PAGE = {
  items: [
    {
      userId: 'member-1',
      email: 'bob@demo.test',
      displayName: 'Bob Durand',
      role: 'MEMBER',
      joinedAt: '2026-10-01T09:00:00Z',
    },
  ],
  page: 1,
  pageSize: 100,
  total: 1,
};

describe('LendingFormPage', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('n’envoie qu’un seul prêt lors d’un double clic sur « Enregistrer le prêt »', async () => {
    let releaseLoan: (response: Response) => void = () => undefined;
    const pendingLoan = new Promise<Response>((resolve) => {
      releaseLoan = resolve;
    });

    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockImplementation((input, init) => {
      const url = String(input);
      if (init?.method === 'POST' && url === '/api/v1/loans') {
        return pendingLoan;
      }
      if (url.startsWith('/api/v1/assets')) {
        return Promise.resolve(jsonResponse(ASSET_PAGE));
      }
      if (url.startsWith('/api/v1/members')) {
        return Promise.resolve(jsonResponse(MEMBER_PAGE));
      }
      return Promise.resolve(jsonResponse({ error: { code: 'NOT_FOUND', message: 'Inconnu' } }, 404));
    });

    renderInApp(<LendingFormPage />, {
      route: '/prets/nouveau?assetId=asset-1',
      path: '/prets/nouveau',
      auth: anonymousAuth({ status: 'authenticated' }),
    });

    await userEvent.selectOptions(await screen.findByLabelText(/Emprunteur/), 'member-1');
    const submit = screen.getByRole('button', { name: 'Enregistrer le prêt' });
    await userEvent.dblClick(submit);

    await waitFor(() => expect(submit).toBeDisabled());
    const loanCalls = fetchSpy.mock.calls.filter(
      ([input, init]) => String(input) === '/api/v1/loans' && init?.method === 'POST',
    );
    expect(loanCalls).toHaveLength(1);

    releaseLoan(jsonResponse({ id: 'loan-1' }, 201));
  });

  it('exige un emprunteur avant tout envoi', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = String(input);
      return Promise.resolve(jsonResponse(url.startsWith('/api/v1/assets') ? ASSET_PAGE : MEMBER_PAGE));
    });

    renderInApp(<LendingFormPage />, { route: '/prets/nouveau?assetId=asset-1', path: '/prets/nouveau' });

    await userEvent.click(await screen.findByRole('button', { name: 'Enregistrer le prêt' }));

    expect(screen.getByText('Choisissez un emprunteur.')).toBeInTheDocument();
  });
});
