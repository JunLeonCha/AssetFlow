import { describe, expect, it } from 'vitest';
import { PASSWORD_MIN_LENGTH, validateLogin, validatePassword, validateRegister } from './authValidation';

describe('validateLogin', () => {
  it('exige une adresse et un mot de passe', () => {
    expect(validateLogin({ email: '', password: '' })).toEqual({
      email: "L'adresse e-mail est obligatoire.",
      password: 'Le mot de passe est obligatoire.',
    });
  });

  it('accepte des identifiants bien formés, sans contrôler la force du mot de passe', () => {
    expect(validateLogin({ email: 'alice@demo.test', password: 'x' })).toEqual({});
  });

  it('refuse une adresse sans domaine', () => {
    expect(validateLogin({ email: 'alice@demo', password: 'x' }).email).toBe(
      "L'adresse e-mail n'est pas valide.",
    );
  });
});

describe('validatePassword', () => {
  it(`exige au moins ${PASSWORD_MIN_LENGTH} caractères`, () => {
    expect(validatePassword('court')).toBe(
      `Le mot de passe doit contenir au moins ${PASSWORD_MIN_LENGTH} caractères.`,
    );
    expect(validatePassword('douze-caracteres')).toBeUndefined();
  });
});

describe('validateRegister', () => {
  it('signale tous les champs invalides à la fois', () => {
    const errors = validateRegister({ workspaceName: ' ', displayName: '', email: 'x', password: 'court' });

    expect(Object.keys(errors).sort()).toEqual(['displayName', 'email', 'password', 'workspaceName']);
  });
});
