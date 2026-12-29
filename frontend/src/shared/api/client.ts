export type ApiFieldErrors = Record<string, string[]>;

/** Erreur renvoyée par l'API, avec le code stable et, pour une validation, les messages par champ. */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fields: ApiFieldErrors | undefined;

  constructor(status: number, code: string, message: string, fields?: ApiFieldErrors) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fields = fields;
  }
}

type Method = 'GET' | 'POST' | 'PATCH' | 'DELETE';

interface RequestOptions {
  method?: Method;
  body?: unknown;
  signal?: AbortSignal;
}

/** En-tête exigé par l'API sur les requêtes qui modifient l'état (protection CSRF). */
export const CSRF_HEADER = { 'X-Requested-With': 'AssetFlow' } as const;

const AUTH_PATHS = new Set(['/auth/login', '/auth/register']);

let unauthorizedListener: (() => void) | null = null;

/** Enregistre le callback appelé quand une requête authentifiée reçoit 401 (session expirée). */
export function onUnauthorized(listener: (() => void) | null): void {
  unauthorizedListener = listener;
}

export async function apiFetch<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, signal } = options;
  const headers: Record<string, string> = { Accept: 'application/json', ...CSRF_HEADER };
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }

  let response: Response;
  try {
    response = await fetch(`/api/v1${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      credentials: 'same-origin',
      signal,
    });
  } catch (cause) {
    if (isAbortError(cause)) {
      throw cause;
    }
    throw new ApiError(
      0,
      'NETWORK_ERROR',
      'Impossible de joindre le serveur. Vérifiez votre connexion et réessayez.',
    );
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const payload = await readJson(response);
  if (!response.ok) {
    if (response.status === 401 && !AUTH_PATHS.has(path)) {
      unauthorizedListener?.();
    }
    const error = readErrorEnvelope(payload, response.status);
    throw new ApiError(response.status, error.code, error.message, error.fields);
  }

  return payload as T;
}

async function readJson(response: Response): Promise<unknown> {
  const text = await response.text();
  if (text.length === 0) {
    return undefined;
  }

  try {
    return JSON.parse(text) as unknown;
  } catch {
    return undefined;
  }
}

interface ErrorEnvelope {
  code: string;
  message: string;
  fields?: ApiFieldErrors;
}

function readErrorEnvelope(payload: unknown, status: number): ErrorEnvelope {
  const error = isRecord(payload) && isRecord(payload.error) ? payload.error : undefined;
  if (error && typeof error.code === 'string' && typeof error.message === 'string') {
    return {
      code: error.code,
      message: error.message,
      fields: isFieldErrors(error.fields) ? error.fields : undefined,
    };
  }

  return { code: 'HTTP_ERROR', message: `Une erreur est survenue (code ${status}).` };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function isFieldErrors(value: unknown): value is ApiFieldErrors {
  return (
    isRecord(value) &&
    Object.values(value).every(
      (messages) => Array.isArray(messages) && messages.every((m) => typeof m === 'string'),
    )
  );
}

function isAbortError(cause: unknown): boolean {
  return cause instanceof DOMException && cause.name === 'AbortError';
}
