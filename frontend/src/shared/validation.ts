import type { ApiFieldErrors } from './api/client';

export type FieldErrors = Record<string, string>;

const EMAIL_PATTERN = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const MAX_EMAIL_LENGTH = 254;

/** Réduit les messages par champ renvoyés par l'API à un seul message lisible par champ. */
export function flattenFieldErrors(fields: ApiFieldErrors): FieldErrors {
  const errors: FieldErrors = {};
  for (const [field, messages] of Object.entries(fields)) {
    errors[field] = messages.join(' ');
  }

  return errors;
}

/** Ne garde que les champs en erreur. Un objet vide signifie que le formulaire est valide. */
export function collectErrors(candidates: Record<string, string | undefined>): FieldErrors {
  const errors: FieldErrors = {};
  for (const [field, message] of Object.entries(candidates)) {
    if (message) {
      errors[field] = message;
    }
  }

  return errors;
}

export function requiredMessage(label: string): string {
  return `${label} est obligatoire.`;
}

export function requiredText(value: string, label: string, maxLength: number): string | undefined {
  const trimmed = value.trim();
  if (trimmed.length === 0) {
    return requiredMessage(label);
  }

  return trimmed.length > maxLength ? `${label} ne doit pas dépasser ${maxLength} caractères.` : undefined;
}

export function optionalText(value: string, label: string, maxLength: number): string | undefined {
  return value.trim().length > maxLength
    ? `${label} ne doit pas dépasser ${maxLength} caractères.`
    : undefined;
}

export function validateEmail(value: string): string | undefined {
  const email = value.trim();
  if (email.length === 0) {
    return requiredMessage("L'adresse e-mail");
  }

  return EMAIL_PATTERN.test(email) && email.length <= MAX_EMAIL_LENGTH
    ? undefined
    : "L'adresse e-mail n'est pas valide.";
}
