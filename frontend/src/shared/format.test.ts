import { describe, expect, it } from 'vitest';
import {
  ASSET_STATUS_LABELS,
  LOAN_STATUS_LABELS,
  daysFromToday,
  endOfDayIso,
  formatDate,
  toDateInputValue,
} from './format';
import { buildQuery, parsePage } from './api/query';
import { hasRole } from './roles';

describe('format', () => {
  it('endOfDayIso situe l’échéance à 23h59 heure locale du jour choisi', () => {
    const due = new Date(endOfDayIso('2026-11-05'));

    expect(due.getFullYear()).toBe(2026);
    expect(due.getMonth()).toBe(10);
    expect(due.getDate()).toBe(5);
    expect(due.getHours()).toBe(23);
    expect(due.getMinutes()).toBe(59);
  });

  it('toDateInputValue produit une date AAAA-MM-JJ', () => {
    expect(toDateInputValue(new Date(2026, 0, 7))).toBe('2026-01-07');
  });

  it('daysFromToday ajoute des jours calendaires à aujourd’hui', () => {
    const expected = new Date();
    expected.setDate(expected.getDate() + 3);

    expect(daysFromToday(3)).toBe(toDateInputValue(expected));
  });

  it('formatDate affiche un tiret quand il n’y a pas de date', () => {
    expect(formatDate(null)).toBe('—');
    expect(formatDate(undefined)).toBe('—');
  });

  it('les libellés couvrent tous les statuts de l’API', () => {
    expect(Object.keys(ASSET_STATUS_LABELS)).toEqual(['AVAILABLE', 'LOANED', 'ARCHIVED']);
    expect(Object.keys(LOAN_STATUS_LABELS)).toEqual(['ACTIVE', 'OVERDUE', 'RETURNED']);
  });
});

describe('query helpers', () => {
  it('buildQuery ignore les valeurs vides et encode le reste', () => {
    expect(buildQuery({ search: 'Caméra HD', status: '', category: undefined, page: 2 })).toBe(
      '?search=Cam%C3%A9ra+HD&page=2',
    );
    expect(buildQuery({ status: '' })).toBe('');
  });

  it('parsePage revient à la première page pour une valeur invalide', () => {
    expect(parsePage('3')).toBe(3);
    expect(parsePage('abc')).toBe(1);
    expect(parsePage('0')).toBe(1);
    expect(parsePage(null)).toBe(1);
  });
});

describe('hasRole', () => {
  it.each([
    ['MEMBER', 'MEMBER', true],
    ['MEMBER', 'MANAGER', false],
    ['MANAGER', 'MANAGER', true],
    ['ADMIN', 'MANAGER', true],
    ['MANAGER', 'ADMIN', false],
  ] as const)('%s satisfait le rôle minimal %s : %s', (role, minimum, expected) => {
    expect(hasRole(role, minimum)).toBe(expected);
  });
});
