import { collectErrors, type FieldErrors } from '../../shared/validation';

/** Une réservation dure au plus un an (RES-01). Miroir de la règle côté API. */
export const MAX_RESERVATION_DAYS = 365;

export interface ReservationFormValues {
  assetId: string;
  borrowerId: string;
  startsOn: string;
  endsOn: string;
}

const MS_PER_DAY = 86_400_000;

/** Nombre de jours entre deux dates AAAA-MM-JJ (comparaison en UTC pour éviter les décalages d'heure d'été). */
export function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / MS_PER_DAY);
}

export function validateStartsOn(value: string, today: string): string | undefined {
  if (value.length === 0) {
    return 'La date de début est obligatoire.';
  }

  return value < today ? 'La réservation ne peut pas commencer dans le passé.' : undefined;
}

export function validateEndsOn(startsOn: string, endsOn: string): string | undefined {
  if (endsOn.length === 0) {
    return 'La date de fin est obligatoire.';
  }

  if (startsOn.length > 0 && endsOn < startsOn) {
    return 'La fin doit être postérieure ou égale au début.';
  }

  if (startsOn.length > 0 && daysBetween(startsOn, endsOn) > MAX_RESERVATION_DAYS) {
    return `Une réservation ne peut pas dépasser ${MAX_RESERVATION_DAYS} jours.`;
  }

  return undefined;
}

export function validateReservation(values: ReservationFormValues, today: string): FieldErrors {
  return collectErrors({
    assetId: values.assetId.length === 0 ? 'Choisissez un actif.' : undefined,
    borrowerId: values.borrowerId.length === 0 ? 'Choisissez un collaborateur.' : undefined,
    startsOn: validateStartsOn(values.startsOn, today),
    endsOn: validateEndsOn(values.startsOn, values.endsOn),
  });
}
