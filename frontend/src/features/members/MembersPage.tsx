import { useState } from 'react';
import type { FormEvent } from 'react';
import { useSearchParams } from 'react-router';
import { PAGE_SIZE, parsePage } from '../../shared/api/query';
import type { Role } from '../../shared/api/types';
import { ROLE_LABELS, formatDate } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { errorMessage } from '../../shared/errors';
import {
  Alert,
  Button,
  EmptyState,
  ErrorState,
  Pagination,
  SelectField,
  Spinner,
  TextField,
} from '../../shared/ui/primitives';
import { flattenFieldErrors, type FieldErrors } from '../../shared/validation';
import { ApiError } from '../../shared/api/client';
import { membersApi } from './membersApi';
import { validateMember, type MemberFormValues } from './memberValidation';

const ROLE_OPTIONS: Role[] = ['MEMBER', 'MANAGER', 'ADMIN'];
const EMPTY_MEMBER: MemberFormValues = { email: '', displayName: '', password: '', role: 'MEMBER' };

/** Gestion des comptes et des rôles, réservée à l'administrateur. */
export function MembersPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const page = parsePage(searchParams.get('page'));
  const { state, reload } = useAsyncResource(searchParams.toString(), (signal) =>
    membersApi.list({ page, pageSize: PAGE_SIZE }, signal),
  );

  const [notice, setNotice] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  async function changeRole(userId: string, displayName: string, role: Role) {
    setNotice(null);
    setActionError(null);
    try {
      await membersApi.changeRole(userId, role);
      setNotice(`Rôle de ${displayName} mis à jour : ${ROLE_LABELS[role]}.`);
      reload();
    } catch (error) {
      setActionError(errorMessage(error));
      reload();
    }
  }

  function goToPage(target: number) {
    const next = new URLSearchParams(searchParams);
    next.set('page', String(target));
    setSearchParams(next);
  }

  return (
    <section className="space-y-8">
      <header>
        <h1 className="text-2xl font-semibold text-slate-900">Collaborateurs</h1>
        <p className="text-sm text-slate-600">
          Ajoutez les comptes de votre équipe et définissez leurs droits.
        </p>
      </header>

      {notice && <Alert tone="success">{notice}</Alert>}
      {actionError && <Alert tone="error">{actionError}</Alert>}

      <CreateMemberForm
        onCreated={(displayName) => {
          setNotice(`Compte créé pour ${displayName}. Communiquez-lui son mot de passe initial.`);
          reload();
        }}
      />

      {state.status === 'loading' && <Spinner />}
      {state.status === 'error' && <ErrorState error={state.error} onRetry={reload} />}
      {state.status === 'ready' && state.data.total === 0 && (
        <EmptyState title="Aucun collaborateur pour l'instant." />
      )}
      {state.status === 'ready' && state.data.total > 0 && (
        <div className="space-y-4">
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm ring-1 ring-slate-200">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <caption className="sr-only">Liste des collaborateurs et de leurs rôles</caption>
              <thead className="bg-slate-50 text-left text-slate-600">
                <tr>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Nom
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    E-mail
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Rôle
                  </th>
                  <th scope="col" className="px-4 py-3 font-medium">
                    Membre depuis
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {state.data.items.map((member) => (
                  <tr key={member.userId}>
                    <td className="px-4 py-3 font-medium text-slate-900">{member.displayName}</td>
                    <td className="px-4 py-3">{member.email}</td>
                    <td className="px-4 py-3">
                      <label className="sr-only" htmlFor={`role-${member.userId}`}>
                        Rôle de {member.displayName}
                      </label>
                      <select
                        id={`role-${member.userId}`}
                        className="rounded-md border-0 py-1 text-sm ring-1 ring-inset ring-slate-300 focus:ring-2 focus:ring-indigo-600"
                        value={member.role}
                        onChange={(event) =>
                          changeRole(member.userId, member.displayName, event.target.value as Role)
                        }
                      >
                        {ROLE_OPTIONS.map((role) => (
                          <option key={role} value={role}>
                            {ROLE_LABELS[role]}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td className="px-4 py-3">{formatDate(member.joinedAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination
            page={state.data.page}
            pageSize={state.data.pageSize}
            total={state.data.total}
            onPageChange={goToPage}
          />
        </div>
      )}
    </section>
  );
}

function CreateMemberForm({ onCreated }: { onCreated: (displayName: string) => void }) {
  const [values, setValues] = useState<MemberFormValues>(EMPTY_MEMBER);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) {
      return;
    }

    const validation = validateMember(values);
    setErrors(validation);
    setFormError(null);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setBusy(true);
    try {
      const created = await membersApi.create({
        email: values.email.trim(),
        displayName: values.displayName.trim(),
        password: values.password,
        role: values.role,
      });
      setValues(EMPTY_MEMBER);
      onCreated(created.displayName);
    } catch (error) {
      if (error instanceof ApiError && error.code === 'EMAIL_ALREADY_USED') {
        setErrors({ email: error.message });
      } else if (error instanceof ApiError && error.fields) {
        setErrors(flattenFieldErrors(error.fields));
      }
      setFormError(errorMessage(error));
    } finally {
      setBusy(false);
    }
  }

  return (
    <form
      className="grid gap-4 rounded-lg bg-white p-6 shadow-sm ring-1 ring-slate-200 sm:grid-cols-2"
      noValidate
      onSubmit={handleSubmit}
    >
      <h2 className="text-lg font-semibold text-slate-900 sm:col-span-2">Ajouter un collaborateur</h2>
      {formError && (
        <div className="sm:col-span-2">
          <Alert tone="error">{formError}</Alert>
        </div>
      )}

      <TextField
        label="Nom"
        name="displayName"
        value={values.displayName}
        error={errors.displayName}
        onChange={(event) => setValues({ ...values, displayName: event.target.value })}
      />
      <TextField
        label="Adresse e-mail"
        name="email"
        type="email"
        value={values.email}
        error={errors.email}
        onChange={(event) => setValues({ ...values, email: event.target.value })}
      />
      <TextField
        label="Mot de passe initial"
        name="password"
        type="password"
        autoComplete="new-password"
        hint="12 caractères minimum. Le collaborateur pourra le conserver."
        value={values.password}
        error={errors.password}
        onChange={(event) => setValues({ ...values, password: event.target.value })}
      />
      <SelectField
        label="Rôle"
        name="role"
        value={values.role}
        onChange={(event) => setValues({ ...values, role: event.target.value as Role })}
      >
        {ROLE_OPTIONS.map((role) => (
          <option key={role} value={role}>
            {ROLE_LABELS[role]}
          </option>
        ))}
      </SelectField>

      <div className="flex justify-end sm:col-span-2">
        <Button type="submit" loading={busy}>
          Créer le compte
        </Button>
      </div>
    </form>
  );
}
