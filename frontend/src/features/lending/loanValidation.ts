import { collectErrors, type FieldErrors } from '../../shared/validation';

export interface LoanFormValues {
  assetId: string;
  borrowerId: string;
  /** Date au format AAAA-MM-JJ, facultative. Vide = prêt sans échéance. */
  dueDate: string;
}

/** Une échéance peut être aujourd'hui, mais pas dans le passé (AS-05). Comparaison de dates ISO, donc lexicographique. */
export function validateDueDate(value: string, today: string): string | undefined {
  if (value.length === 0) {
    return undefined;
  }

  return value < today ? "La date d'échéance ne peut pas être antérieure à aujourd'hui." : undefined;
}

export function validateLoan(values: LoanFormValues, today: string): FieldErrors {
  return collectErrors({
    assetId: values.assetId.length === 0 ? 'Choisissez un actif.' : undefined,
    borrowerId: values.borrowerId.length === 0 ? 'Choisissez un emprunteur.' : undefined,
    dueDate: validateDueDate(values.dueDate, today),
  });
}
