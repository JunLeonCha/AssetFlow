import { ApiError } from './api/client';

/** Message lisible pour l'utilisateur, quelle que soit la nature de l'erreur. */
export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  return 'Une erreur inattendue est survenue. Réessayez dans quelques instants.';
}
