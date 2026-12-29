import type { NotificationKind } from '../../shared/api/types';

export const NOTIFICATION_KIND_LABELS: Record<NotificationKind, string> = {
  LOAN_STARTED: 'Prêt',
  LOAN_OVERDUE: 'Retard',
  RESERVATION_CREATED: 'Réservation',
  RESERVATION_CANCELLED: 'Annulation',
  RESERVATION_STARTING: 'Réservation du jour',
};

/** Intervalle de rafraîchissement du compteur de la cloche, en millisecondes. */
export const UNREAD_POLL_INTERVAL_MS = 60_000;
