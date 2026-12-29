import { useState } from 'react';
import type { ChangeEvent, FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { ApiError, apiFetch } from '../../shared/api/client';
import type { Profile } from '../../shared/api/types';
import { errorMessage } from '../../shared/errors';
import { Alert, Button, TextField } from '../../shared/ui/primitives';
import { flattenFieldErrors, type FieldErrors } from '../../shared/validation';
import { useAuth } from './authStore';
import { PASSWORD_MIN_LENGTH, validateRegister } from './authValidation';

const EMPTY_VALUES = { workspaceName: '', displayName: '', email: '', password: '' };

export function RegisterPage() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const [values, setValues] = useState(EMPTY_VALUES);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  function update(field: keyof typeof EMPTY_VALUES) {
    return (event: ChangeEvent<HTMLInputElement>) => setValues({ ...values, [field]: event.target.value });
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitting) {
      return;
    }

    const validation = validateRegister(values);
    setErrors(validation);
    setServerError(null);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setSubmitting(true);
    try {
      const profile = await apiFetch<Profile>('/auth/register', {
        method: 'POST',
        body: {
          workspaceName: values.workspaceName.trim(),
          displayName: values.displayName.trim(),
          email: values.email.trim(),
          password: values.password,
        },
      });
      signIn(profile);
      navigate('/', { replace: true });
    } catch (error) {
      setErrors(error instanceof ApiError && error.fields ? flattenFieldErrors(error.fields) : {});
      setServerError(errorMessage(error));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center px-4 py-10">
      <div className="w-full max-w-md rounded-xl bg-white p-8 shadow-sm ring-1 ring-slate-200">
        <h1 className="text-xl font-semibold text-slate-900">Créer un espace de travail</h1>
        <p className="mt-1 text-sm text-slate-600">
          Vous en serez l'administrateur. Vous pourrez ensuite ajouter vos collaborateurs.
        </p>

        <form className="mt-6 space-y-4" noValidate onSubmit={handleSubmit}>
          {serverError && <Alert tone="error">{serverError}</Alert>}

          <TextField
            label="Nom de l'espace"
            name="workspaceName"
            value={values.workspaceName}
            error={errors.workspaceName}
            onChange={update('workspaceName')}
          />
          <TextField
            label="Votre nom"
            name="displayName"
            autoComplete="name"
            value={values.displayName}
            error={errors.displayName}
            onChange={update('displayName')}
          />
          <TextField
            label="Adresse e-mail"
            name="email"
            type="email"
            autoComplete="username"
            value={values.email}
            error={errors.email}
            onChange={update('email')}
          />
          <TextField
            label="Mot de passe"
            name="password"
            type="password"
            autoComplete="new-password"
            hint={`${PASSWORD_MIN_LENGTH} caractères minimum.`}
            value={values.password}
            error={errors.password}
            onChange={update('password')}
          />

          <Button type="submit" className="w-full" loading={submitting}>
            Créer mon espace
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-slate-600">
          Déjà inscrit ?{' '}
          <Link className="font-medium text-indigo-700 hover:underline" to="/connexion">
            Se connecter
          </Link>
        </p>
      </div>
    </div>
  );
}
