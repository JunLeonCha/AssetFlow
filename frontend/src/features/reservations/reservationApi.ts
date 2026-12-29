import { apiFetch } from '../../shared/api/client';
import { buildQuery } from '../../shared/api/query';
import type { Page, Reservation, ReservationStatusFilter } from '../../shared/api/types';

export interface ReservationFormBody {
  assetId: string;
  borrowerId: string;
  /** Dates au format AAAA-MM-JJ, bornes incluses. */
  startsOn: string;
  endsOn: string;
}

export interface ReservationListQuery {
  status: ReservationStatusFilter;
  assetId?: string;
  page: number;
  pageSize: number;
}

export const reservationApi = {
  /** Toutes les réservations de l'espace (gestionnaires). */
  list: (query: ReservationListQuery, signal?: AbortSignal) =>
    apiFetch<Page<Reservation>>(`/reservations${buildQuery(query)}`, { signal }),

  /** Les réservations de l'utilisateur connecté (tous les rôles). */
  listMine: (query: Omit<ReservationListQuery, 'assetId'>, signal?: AbortSignal) =>
    apiFetch<Page<Reservation>>(`/me/reservations${buildQuery(query)}`, { signal }),

  create: (body: ReservationFormBody) => apiFetch<Reservation>('/reservations', { method: 'POST', body }),

  cancel: (reservationId: string) =>
    apiFetch<Reservation>(`/reservations/${reservationId}/cancel`, { method: 'POST' }),
};
