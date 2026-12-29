import { afterEach, describe, expect, it, vi } from 'vitest';
import { jsonResponse } from '../../test/render';
import { ApiError, CSRF_HEADER, apiFetch, onUnauthorized } from './client';

describe('apiFetch', () => {
  afterEach(() => {
    onUnauthorized(null);
  });

  it('envoie l’en-tête CSRF et le corps JSON, puis renvoie la réponse décodée', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse({ id: 'a-1' }, 201));

    const result = await apiFetch<{ id: string }>('/assets', { method: 'POST', body: { name: 'PC' } });

    expect(result).toEqual({ id: 'a-1' });
    const [url, init] = fetchSpy.mock.calls[0]!;
    expect(url).toBe('/api/v1/assets');
    expect(init?.method).toBe('POST');
    expect(new Headers(init?.headers).get('X-Requested-With')).toBe(CSRF_HEADER['X-Requested-With']);
    expect(init?.body).toBe(JSON.stringify({ name: 'PC' }));
  });

  it('transforme l’enveloppe d’erreur de l’API en ApiError avec les messages par champ', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse(
        {
          error: {
            code: 'VALIDATION_ERROR',
            message: 'Requête invalide',
            requestId: 'r-1',
            fields: { name: ['Obligatoire.'] },
          },
        },
        400,
      ),
    );

    const error = await apiFetch('/assets', { method: 'POST', body: {} }).catch((caught: unknown) => caught);

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({
      status: 400,
      code: 'VALIDATION_ERROR',
      message: 'Requête invalide',
      fields: { name: ['Obligatoire.'] },
    });
  });

  it('prévient le listener quand une requête authentifiée reçoit 401, mais pas à l’échec de connexion', async () => {
    const listener = vi.fn();
    onUnauthorized(listener);

    vi.spyOn(globalThis, 'fetch').mockResolvedValueOnce(
      jsonResponse({ error: { code: 'UNAUTHENTICATED', message: 'Authentification requise.' } }, 401),
    );
    await expect(apiFetch('/assets')).rejects.toBeInstanceOf(ApiError);
    expect(listener).toHaveBeenCalledTimes(1);

    vi.spyOn(globalThis, 'fetch').mockResolvedValueOnce(
      jsonResponse({ error: { code: 'INVALID_CREDENTIALS', message: 'Identifiants incorrects.' } }, 401),
    );
    await expect(apiFetch('/auth/login', { method: 'POST', body: {} })).rejects.toBeInstanceOf(ApiError);
    expect(listener).toHaveBeenCalledTimes(1);
  });

  it('signale une panne réseau avec le code NETWORK_ERROR', async () => {
    vi.spyOn(globalThis, 'fetch').mockRejectedValue(new TypeError('Failed to fetch'));

    await expect(apiFetch('/auth/me')).rejects.toMatchObject({ code: 'NETWORK_ERROR', status: 0 });
  });

  it('accepte une réponse 204 sans corps', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response(null, { status: 204 }));

    await expect(apiFetch('/auth/logout', { method: 'POST' })).resolves.toBeUndefined();
  });

  it('garde un message générique quand la réponse d’erreur n’est pas au format attendu', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response('<html>Bad Gateway</html>', { status: 502 }),
    );

    await expect(apiFetch('/assets')).rejects.toMatchObject({ status: 502, code: 'HTTP_ERROR' });
  });
});
