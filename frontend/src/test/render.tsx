import type { ReactElement } from 'react';
import { render } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { vi } from 'vitest';
import { AuthContext, type AuthContextValue } from '../features/auth/authStore';

/** Contexte d'authentification de test : anonyme par défaut, méthodes espionnées. */
export function anonymousAuth(overrides: Partial<AuthContextValue> = {}): AuthContextValue {
  return {
    profile: null,
    status: 'anonymous',
    signIn: vi.fn(),
    signOut: vi.fn().mockResolvedValue(undefined),
    ...overrides,
  };
}

interface RenderOptions {
  route?: string;
  path?: string;
  auth?: AuthContextValue;
}

/** Rend un écran dans un routeur mémoire et un contexte d'authentification de test. */
export function renderInApp(
  ui: ReactElement,
  { route = '/', path = '/', auth = anonymousAuth() }: RenderOptions = {},
) {
  return render(
    <AuthContext.Provider value={auth}>
      <MemoryRouter initialEntries={[route]}>
        <Routes>
          <Route path={path} element={ui} />
          <Route path="*" element={<p>Autre page</p>} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  );
}

/** Réponse JSON, comme celle de l'API. */
export function jsonResponse(body: unknown, status = 200): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}
