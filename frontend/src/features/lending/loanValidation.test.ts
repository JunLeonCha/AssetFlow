import { describe, expect, it } from 'vitest';
import { validateDueDate, validateLoan } from './loanValidation';

const TODAY = '2026-10-28';

describe('validateDueDate', () => {
  it('accepte un prêt sans échéance', () => {
    expect(validateDueDate('', TODAY)).toBeUndefined();
  });

  it('accepte aujourd’hui comme échéance', () => {
    expect(validateDueDate(TODAY, TODAY)).toBeUndefined();
  });

  it('refuse une échéance passée (AS-05)', () => {
    expect(validateDueDate('2026-10-27', TODAY)).toBe(
      "La date d'échéance ne peut pas être antérieure à aujourd'hui.",
    );
  });
});

describe('validateLoan', () => {
  it('exige un actif et un emprunteur', () => {
    expect(validateLoan({ assetId: '', borrowerId: '', dueDate: '' }, TODAY)).toEqual({
      assetId: 'Choisissez un actif.',
      borrowerId: 'Choisissez un emprunteur.',
    });
  });

  it('accepte un prêt complet', () => {
    expect(validateLoan({ assetId: 'a', borrowerId: 'b', dueDate: '2026-11-04' }, TODAY)).toEqual({});
  });
});
