import { useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { ApiError } from '../../shared/api/client';
import { endOfDayIso, daysFromToday, toDateInputValue } from '../../shared/format';
import { useAsyncResource } from '../../shared/hooks/useAsyncResource';
import { errorMessage } from '../../shared/errors';
import {
  Alert,
  Button,
  EmptyState,
  ErrorState,
  SelectField,
  Spinner,
  TextField,
} from '../../shared/ui/primitives';
import type { FieldErrors } from '../../shared/validation';
import { assetApi } from '../inventory/assetApi';
import { membersApi } from '../members/membersApi';
import { lendingApi } from './lendingApi';
import { validateLoan, type LoanFormValues } from './loanValidation';

const DEFAULT_LOAN_DAYS = 7;

export function LendingFormPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const today = toDateInputValue(new Date());
  const submitting = useRef(false);

  const [values, setValues] = useState<LoanFormValues>(() => ({
    assetId: searchParams.get('assetId') ?? '',
    borrowerId: searchParams.get('borrowerId') ?? '',
    dueDate: daysFromToday(DEFAULT_LOAN_DAYS),
  }));
  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const options = useAsyncResource('lending-options', (signal) =>
    Promise.all([
      assetApi.list({ status: 'AVAILABLE', page: 1, pageSize: 100 }, signal),
      membersApi.list({ page: 1, pageSize: 100 }, signal),
    ]),
  );

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // Garde synchrone : un double clic avant le rendu ne doit pas envoyer deux prêts.
    if (submitting.current) {
      return;
    }

    const validation = validateLoan(values, today);
    setErrors(validation);
    setFormError(null);
    if (Object.keys(validation).length > 0) {
      return;
    }

    submitting.current = true;
    setBusy(true);
    try {
      await lendingApi.lend({
        assetId: values.assetId,
        borrowerId: values.borrowerId,
        dueAt: values.dueDate ? endOfDayIso(values.dueDate) : null,
        reservationId: searchParams.get('reservationId'),
      });
      navigate(`/inventaire/${values.assetId}`, { state: { message: 'Prêt enregistré.' } });
    } catch (error) {
      if (error instanceof ApiError && error.fields?.dueAt) {
        setErrors({ dueDate: error.fields.dueAt.join(' ') });
      }
      setFormError(errorMessage(error));
    } finally {
      submitting.current = false;
      setBusy(false);
    }
  }

  return (
    <section className="mx-auto max-w-2xl space-y-6">
      <nav aria-label="Fil d'Ariane" className="text-sm">
        <Link className="text-indigo-700 hover:underline" to="/inventaire">
          ← Inventaire
        </Link>
      </nav>

      <div className="rounded-lg bg-white p-6 shadow-sm ring-1 ring-slate-200">
        <h1 className="text-2xl font-semibold text-slate-900">Prêter un matériel</h1>
        <p className="mt-1 text-sm text-slate-600">Un actif ne peut avoir qu'un prêt en cours à la fois.</p>

        {options.state.status === 'loading' && (
          <div className="mt-6">
            <Spinner />
          </div>
        )}
        {options.state.status === 'error' && (
          <div className="mt-6">
            <ErrorState error={options.state.error} onRetry={options.reload} />
          </div>
        )}

        {options.state.status === 'ready' && (
          <form className="mt-6 space-y-5" noValidate onSubmit={handleSubmit}>
            {formError && <Alert tone="error">{formError}</Alert>}

            {options.state.data[0].total === 0 ? (
              <EmptyState
                title="Aucun actif disponible pour le moment."
                description="Un actif rendu ou ajouté à l'inventaire apparaîtra ici."
              />
            ) : (
              <SelectField
                label="Actif"
                name="assetId"
                required
                value={values.assetId}
                error={errors.assetId}
                onChange={(event) => setValues({ ...values, assetId: event.target.value })}
              >
                <option value="">Choisir un actif</option>
                {options.state.data[0].items.map((asset) => (
                  <option key={asset.id} value={asset.id}>
                    {asset.inventoryCode} — {asset.name}
                  </option>
                ))}
              </SelectField>
            )}

            <SelectField
              label="Emprunteur"
              name="borrowerId"
              required
              value={values.borrowerId}
              error={errors.borrowerId}
              onChange={(event) => setValues({ ...values, borrowerId: event.target.value })}
            >
              <option value="">Choisir un collaborateur</option>
              {options.state.data[1].items.map((member) => (
                <option key={member.userId} value={member.userId}>
                  {member.displayName} ({member.email})
                </option>
              ))}
            </SelectField>

            <TextField
              label="Échéance (facultative)"
              name="dueDate"
              type="date"
              min={today}
              value={values.dueDate}
              hint="Le retard est signalé à partir du lendemain de cette date."
              error={errors.dueDate}
              onChange={(event) => setValues({ ...values, dueDate: event.target.value })}
            />

            <div className="flex flex-wrap justify-end gap-3">
              <Link
                to="/inventaire"
                className="rounded-md px-4 py-2 text-sm font-medium text-slate-700 ring-1 ring-inset ring-slate-300 hover:bg-slate-50"
              >
                Annuler
              </Link>
              <Button type="submit" loading={busy} disabled={options.state.data[0].total === 0}>
                Enregistrer le prêt
              </Button>
            </div>
          </form>
        )}
      </div>
    </section>
  );
}
