import { validatePassword } from '../auth/authValidation';
import type { Role } from '../../shared/api/types';
import { collectErrors, requiredText, validateEmail, type FieldErrors } from '../../shared/validation';

export interface MemberFormValues {
  email: string;
  displayName: string;
  password: string;
  role: Role;
}

export function validateMember(values: MemberFormValues): FieldErrors {
  return collectErrors({
    email: validateEmail(values.email),
    displayName: requiredText(values.displayName, 'Le nom', 80),
    password: validatePassword(values.password),
  });
}
