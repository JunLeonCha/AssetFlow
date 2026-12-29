export const PAGE_SIZE = 20;

/** Lit un numéro de page dans l'URL. Toute valeur invalide revient à la première page. */
export function parsePage(raw: string | null): number {
  const page = Number(raw);
  return Number.isInteger(page) && page >= 1 ? page : 1;
}

/** Construit une query string à partir des paramètres renseignés (les valeurs vides sont ignorées). */
export function buildQuery(params: object): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      search.set(key, String(value));
    }
  }

  const text = search.toString();
  return text.length > 0 ? `?${text}` : '';
}
