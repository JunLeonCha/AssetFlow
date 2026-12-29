import type { LoanStatusFilter } from '../../shared/api/types';

export const LOAN_TABS: ReadonlyArray<{ value: LoanStatusFilter; label: string }> = [
  { value: 'OVERDUE', label: 'En retard' },
  { value: 'ACTIVE', label: 'En cours' },
  { value: 'RETURNED', label: 'Retournés' },
  { value: 'ALL', label: 'Tous' },
];

const LOAN_FILTER_VALUES: ReadonlyArray<LoanStatusFilter> = ['ALL', 'ACTIVE', 'OVERDUE', 'RETURNED'];

/** Lit le filtre d'état de l'URL. Une valeur inconnue revient à « En cours ». */
export function parseLoanFilter(raw: string | null): LoanStatusFilter {
  return LOAN_FILTER_VALUES.find((value) => value === raw) ?? 'ACTIVE';
}
