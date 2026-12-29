import { describe, expect, it } from 'vitest';
import { MAX_RESERVATION_DAYS, daysBetween, validateReservation } from './reservationValidation';

const TODAY = '2026-10-28';

describe('validateReservation', () => {
  it('exige un actif et un collaborateur', () => {
    expect(
      validateReservation({ assetId: '', borrowerId: '', startsOn: TODAY, endsOn: TODAY }, TODAY),
    ).toEqual({
      assetId: 'Choisissez un actif.',
      borrowerId: 'Choisissez un collaborateur.',
    });
  });

  it('refuse une réservation qui commence dans le passé (RES-01)', () => {
    const errors = validateReservation(
      { assetId: 'a', borrowerId: 'b', startsOn: '2026-10-27', endsOn: '2026-10-30' },
      TODAY,
    );

    expect(errors.startsOn).toBe('La réservation ne peut pas commencer dans le passé.');
  });

  it('refuse une fin antérieure au début', () => {
    const errors = validateReservation(
      { assetId: 'a', borrowerId: 'b', startsOn: '2026-11-05', endsOn: '2026-11-04' },
      TODAY,
    );

    expect(errors.endsOn).toBe('La fin doit être postérieure ou égale au début.');
  });

  it(`refuse plus de ${MAX_RESERVATION_DAYS} jours`, () => {
    const errors = validateReservation(
      { assetId: 'a', borrowerId: 'b', startsOn: '2026-11-01', endsOn: '2027-12-01' },
      TODAY,
    );

    expect(errors.endsOn).toBe(`Une réservation ne peut pas dépasser ${MAX_RESERVATION_DAYS} jours.`);
  });

  it('accepte une réservation d’un jour, aujourd’hui compris', () => {
    expect(
      validateReservation({ assetId: 'a', borrowerId: 'b', startsOn: TODAY, endsOn: TODAY }, TODAY),
    ).toEqual({});
  });
});

describe('daysBetween', () => {
  it('compte les jours calendaires, indépendamment de l’heure d’été', () => {
    expect(daysBetween('2026-03-28', '2026-03-30')).toBe(2);
    expect(daysBetween('2026-10-01', '2026-10-31')).toBe(30);
  });
});
