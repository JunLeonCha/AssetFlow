import {
  collectErrors,
  requiredMessage,
  requiredText,
  validateEmail,
  type FieldErrors,
} from '../../shared/validation';

export const PASSWORD_MIN_LENGTH = 12;
export const PASSWORD_MAX_LENGTH = 128;

export function validateLogin(input: { email: string; password: string }): FieldErrors {
  return collectErrors({
    email: validateEmail(input.email),
    password: input.password.length === 0 ? requiredMessage('Le mot de passe') : undefined,
  });
}

export function validatePassword(password: string): string | undefined {
  if (password.length === 0) {
    return requiredMessage('Le mot de passe');
  }

  if (password.length < PASSWORD_MIN_LENGTH) {
    return `Le mot de passe doit contenir au moins ${PASSWORD_MIN_LENGTH} caractères.`;
  }

  return password.length > PASSWORD_MAX_LENGTH
    ? `Le mot de passe ne doit pas dépasser ${PASSWORD_MAX_LENGTH} caractères.`
    : undefined;
}

export function validateRegister(input: {
  workspaceName: string;
  displayName: string;
  email: string;
  password: string;
}): FieldErrors {
  return collectErrors({
    workspaceName: requiredText(input.workspaceName, "Le nom de l'espace", 120),
    displayName: requiredText(input.displayName, 'Votre nom', 80),
    email: validateEmail(input.email),
    password: validatePassword(input.password),
  });
}
