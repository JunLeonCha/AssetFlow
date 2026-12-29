import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router';
import { ApiError, apiFetch } from '../../shared/api/client';
import type { Profile } from '../../shared/api/types';
import { errorMessage } from '../../shared/errors';
import { Alert, Button, TextField } from '../../shared/ui/primitives';
import { flattenFieldErrors, type FieldErrors } from '../../shared/validation';
import { useAuth } from './authStore';
import { validateLogin } from './authValidation';

export function LoginPage() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [values, setValues] = useState({ email: '', password: '' });
  const [errors, setErrors] = useState<FieldErrors>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const from = readFromState(location.state) ?? '/';

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitting) {
      return;
    }

    const validation = validateLogin(values);
    setErrors(validation);
    setServerError(null);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setSubmitting(true);
    try {
      const profile = await apiFetch<Profile>('/auth/login', {
        method: 'POST',
        body: { email: values.email.trim(), password: values.password },
      });
      signIn(profile);
      navigate(from, { replace: true });
    } catch (error) {
      setErrors(error instanceof ApiError && error.fields ? flattenFieldErrors(error.fields) : {});
      setServerError(errorMessage(error));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center px-4">
      <div className="w-full max-w-sm rounded-xl bg-white p-8 shadow-sm ring-1 ring-slate-200">
        <h1 className="text-xl font-semibold text-slate-900">Connexion à AssetFlow</h1>

        <form className="mt-6 space-y-4" noValidate onSubmit={handleSubmit}>
          {serverError && <Alert tone="error">{serverError}</Alert>}

          <TextField
            label="Adresse e-mail"
            name="email"
            type="email"
            autoComplete="username"
            value={values.email}
            error={errors.email}
            onChange={(event) => setValues({ ...values, email: event.target.value })}
          />
          <TextField
            label="Mot de passe"
            name="password"
            type="password"
            autoComplete="current-password"
            value={values.password}
            error={errors.password}
            onChange={(event) => setValues({ ...values, password: event.target.value })}
          />

          <Button type="submit" className="w-full" loading={submitting}>
            Se connecter
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-slate-600">
          Pas encore de compte ?{' '}
          <Link className="font-medium text-indigo-700 hover:underline" to="/inscription">
            Créer un espace de travail
          </Link>
        </p>
      </div>
    </div>
  );
}

function readFromState(state: unknown): string | undefined {
  if (typeof state === 'object' && state !== null && 'from' in state && typeof state.from === 'string') {
    return state.from;
  }

  return undefined;
}
