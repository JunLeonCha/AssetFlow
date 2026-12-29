import { apiFetch } from '../../shared/api/client';
import { buildQuery } from '../../shared/api/query';
import type { Loan, LoanStatusFilter, Page } from '../../shared/api/types';

export interface LendBody {
  assetId: string;
  borrowerId: string;
  dueAt: string | null;
  /** Réservation honorée par ce prêt, le cas échéant (RES-06). */
  reservationId?: string | null;
}

export interface LoanListQuery {
  status: LoanStatusFilter;
  assetId?: string;
  page: number;
  pageSize: number;
}

export const lendingApi = {
  /** Tous les emprunts de l'espace (gestionnaires). */
  list: (query: LoanListQuery, signal?: AbortSignal) =>
    apiFetch<Page<Loan>>(`/loans${buildQuery(query)}`, { signal }),

  /** Les emprunts de l'utilisateur connecté (tous les rôles). */
  listMine: (query: Omit<LoanListQuery, 'assetId'>, signal?: AbortSignal) =>
    apiFetch<Page<Loan>>(`/me/loans${buildQuery(query)}`, { signal }),

  lend: (body: LendBody) => apiFetch<Loan>('/loans', { method: 'POST', body }),

  returnLoan: (loanId: string) => apiFetch<Loan>(`/loans/${loanId}/return`, { method: 'POST' }),
};
