import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { anonymousAuth, jsonResponse, renderInApp } from '../../test/render';
import { LoginPage } from './LoginPage';

const PROFILE = {
  id: 'u-1',
  email: 'alice@demo.test',
  displayName: 'Alice',
  role: 'MANAGER',
  organizationId: 'o-1',
  organizationName: 'Atelier',
};

describe('LoginPage', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('affiche les erreurs de champ sans appeler l’API quand le formulaire est vide', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch');
    renderInApp(<LoginPage />, { route: '/connexion', path: '/connexion' });

    await userEvent.click(screen.getByRole('button', { name: 'Se connecter' }));

    expect(screen.getByText("L'adresse e-mail est obligatoire.")).toBeInTheDocument();
    expect(screen.getByText('Le mot de passe est obligatoire.')).toBeInTheDocument();
    expect(fetchSpy).not.toHaveBeenCalled();
  });

  it('affiche le message de l’API quand les identifiants sont refusés, sans ouvrir de session', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse(
        { error: { code: 'INVALID_CREDENTIALS', message: 'E-mail ou mot de passe incorrect.' } },
        401,
      ),
    );
    const auth = anonymousAuth();
    renderInApp(<LoginPage />, { route: '/connexion', path: '/connexion', auth });

    await userEvent.type(screen.getByLabelText(/Adresse e-mail/), 'alice@demo.test');
    await userEvent.type(screen.getByLabelText(/Mot de passe/), 'mauvais-mot-de-passe');
    await userEvent.click(screen.getByRole('button', { name: 'Se connecter' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('E-mail ou mot de passe incorrect.');
    expect(auth.signIn).not.toHaveBeenCalled();
  });

  it('ouvre la session avec le profil renvoyé par l’API', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse(PROFILE));
    const auth = anonymousAuth();
    renderInApp(<LoginPage />, { route: '/connexion', path: '/connexion', auth });

    await userEvent.type(screen.getByLabelText(/Adresse e-mail/), 'alice@demo.test');
    await userEvent.type(screen.getByLabelText(/Mot de passe/), 'mot-de-passe-long-2026');
    await userEvent.click(screen.getByRole('button', { name: 'Se connecter' }));

    await waitFor(() => expect(auth.signIn).toHaveBeenCalledWith(PROFILE));
  });
});
