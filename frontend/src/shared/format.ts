import type { AssetStatus, LoanStatus, Role } from './api/types';

const dateFormatter = new Intl.DateTimeFormat('fr-FR', { day: '2-digit', month: 'short', year: 'numeric' });
const dateTimeFormatter = new Intl.DateTimeFormat('fr-FR', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

export const ROLE_LABELS: Record<Role, string> = {
  MEMBER: 'Collaborateur',
  MANAGER: 'Gestionnaire',
  ADMIN: 'Administrateur',
};

export const ASSET_STATUS_LABELS: Record<AssetStatus, string> = {
  AVAILABLE: 'Disponible',
  LOANED: 'Prêté',
  ARCHIVED: 'Archivé',
};

export const LOAN_STATUS_LABELS: Record<LoanStatus, string> = {
  ACTIVE: 'En cours',
  OVERDUE: 'En retard',
  RETURNED: 'Retourné',
};

export function formatDate(iso: string | null | undefined): string {
  if (!iso) {
    return '—';
  }

  return dateFormatter.format(new Date(iso));
}

export function formatDateTime(iso: string): string {
  return dateTimeFormatter.format(new Date(iso));
}

/** Date au format AAAA-MM-JJ (valeur d'un champ <input type="date">), en heure locale. */
export function toDateInputValue(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

/**
 * Convertit une date saisie en fin de journée locale (23:59:59), au format ISO 8601 avec décalage.
 * L'échéance est donc valable tout le jour choisi, quel que soit le fuseau de l'utilisateur.
 */
export function endOfDayIso(dateInput: string): string {
  return new Date(`${dateInput}T23:59:59`).toISOString();
}

/** Ajoute un nombre de jours à aujourd'hui et renvoie la date au format AAAA-MM-JJ. */
export function daysFromToday(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return toDateInputValue(date);
}
