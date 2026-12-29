import { useId } from 'react';
import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode, Ref, SelectHTMLAttributes } from 'react';
import { ASSET_STATUS_LABELS, LOAN_STATUS_LABELS } from '../format';
import { errorMessage } from '../errors';
import type { AssetStatus, LoanStatus } from '../api/types';

type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost';

const BUTTON_VARIANTS: Record<ButtonVariant, string> = {
  primary: 'bg-indigo-600 text-white hover:bg-indigo-500 disabled:bg-indigo-300',
  secondary:
    'bg-white text-slate-800 ring-1 ring-inset ring-slate-300 hover:bg-slate-50 disabled:text-slate-400',
  danger: 'bg-rose-600 text-white hover:bg-rose-500 disabled:bg-rose-300',
  ghost: 'text-indigo-700 hover:bg-indigo-50 disabled:text-slate-400',
};

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  loading?: boolean;
  ref?: Ref<HTMLButtonElement>;
}

export function Button({
  variant = 'primary',
  loading = false,
  disabled,
  className = '',
  children,
  ref,
  ...rest
}: ButtonProps) {
  return (
    <button
      ref={ref}
      type="button"
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      className={`inline-flex items-center justify-center gap-2 rounded-md px-4 py-2 text-sm font-medium shadow-sm transition disabled:cursor-not-allowed ${BUTTON_VARIANTS[variant]} ${className}`}
      {...rest}
    >
      {loading && <Spinner small />}
      {children}
    </button>
  );
}

export function Spinner({ small = false, label = 'Chargement…' }: { small?: boolean; label?: string }) {
  return (
    <span className="inline-flex items-center gap-2 text-sm text-slate-500">
      <span
        aria-hidden="true"
        className={`inline-block animate-spin rounded-full border-2 border-current border-t-transparent ${small ? 'h-3.5 w-3.5' : 'h-5 w-5'}`}
      />
      {!small && <span>{label}</span>}
    </span>
  );
}

const INPUT_CLASSES =
  'mt-1 block w-full rounded-md border-0 px-3 py-2 text-sm text-slate-900 shadow-sm ring-1 ring-inset focus:ring-2 focus:ring-indigo-600';

interface FieldProps {
  label: string;
  error?: string;
  hint?: string;
}

function useFieldIds(id: string | undefined, error: string | undefined, hint: string | undefined) {
  const generated = useId();
  const inputId = id ?? generated;
  const describedBy = [error ? `${inputId}-error` : null, !error && hint ? `${inputId}-hint` : null]
    .filter((value): value is string => value !== null)
    .join(' ');

  return { inputId, describedBy: describedBy || undefined };
}

interface TextFieldProps extends InputHTMLAttributes<HTMLInputElement>, FieldProps {}

export function TextField({ label, error, hint, id, ...rest }: TextFieldProps) {
  const { inputId, describedBy } = useFieldIds(id, error, hint);

  return (
    <div>
      <label htmlFor={inputId} className="block text-sm font-medium text-slate-700">
        {label}
        {rest.required && (
          <span aria-hidden="true" className="text-rose-600">
            {' '}
            *
          </span>
        )}
      </label>
      <input
        id={inputId}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        className={`${INPUT_CLASSES} ${error ? 'ring-rose-500' : 'ring-slate-300'}`}
        {...rest}
      />
      <FieldMessages inputId={inputId} error={error} hint={hint} />
    </div>
  );
}

interface SelectFieldProps extends SelectHTMLAttributes<HTMLSelectElement>, FieldProps {}

export function SelectField({ label, error, hint, id, children, ...rest }: SelectFieldProps) {
  const { inputId, describedBy } = useFieldIds(id, error, hint);

  return (
    <div>
      <label htmlFor={inputId} className="block text-sm font-medium text-slate-700">
        {label}
        {rest.required && (
          <span aria-hidden="true" className="text-rose-600">
            {' '}
            *
          </span>
        )}
      </label>
      <select
        id={inputId}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        className={`${INPUT_CLASSES} ${error ? 'ring-rose-500' : 'ring-slate-300'}`}
        {...rest}
      >
        {children}
      </select>
      <FieldMessages inputId={inputId} error={error} hint={hint} />
    </div>
  );
}

function FieldMessages({ inputId, error, hint }: { inputId: string; error?: string; hint?: string }) {
  if (error) {
    return (
      <p id={`${inputId}-error`} className="mt-1 text-sm text-rose-700">
        {error}
      </p>
    );
  }

  return hint ? (
    <p id={`${inputId}-hint`} className="mt-1 text-xs text-slate-500">
      {hint}
    </p>
  ) : null;
}

type Tone = 'success' | 'error' | 'info';

const ALERT_TONES: Record<Tone, string> = {
  success: 'border-emerald-200 bg-emerald-50 text-emerald-800',
  error: 'border-rose-200 bg-rose-50 text-rose-800',
  info: 'border-slate-200 bg-white text-slate-700',
};

export function Alert({ tone = 'info', children }: { tone?: Tone; children: ReactNode }) {
  return (
    <div
      role={tone === 'error' ? 'alert' : 'status'}
      className={`rounded-md border px-4 py-3 text-sm ${ALERT_TONES[tone]}`}
    >
      {children}
    </div>
  );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <Alert tone="error">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <span>{errorMessage(error)}</span>
        {onRetry && (
          <Button variant="secondary" onClick={onRetry}>
            Réessayer
          </Button>
        )}
      </div>
    </Alert>
  );
}

export function EmptyState({
  title,
  description,
  action,
}: {
  title: string;
  description?: string;
  action?: ReactNode;
}) {
  return (
    <div className="rounded-lg border border-dashed border-slate-300 bg-white p-8 text-center">
      <p className="font-medium text-slate-800">{title}</p>
      {description && <p className="mt-1 text-sm text-slate-500">{description}</p>}
      {action && <div className="mt-4">{action}</div>}
    </div>
  );
}

export function Pagination({
  page,
  pageSize,
  total,
  onPageChange,
}: {
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (page: number) => void;
}) {
  const pageCount = Math.max(1, Math.ceil(total / pageSize));

  return (
    <nav aria-label="Pagination" className="flex flex-wrap items-center justify-between gap-3 text-sm">
      <span className="text-slate-600">
        Page {page} sur {pageCount} · {total} résultat{total > 1 ? 's' : ''}
      </span>
      <div className="flex gap-2">
        <Button variant="secondary" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
          Précédent
        </Button>
        <Button variant="secondary" disabled={page >= pageCount} onClick={() => onPageChange(page + 1)}>
          Suivant
        </Button>
      </div>
    </nav>
  );
}

type BadgeTone = 'green' | 'amber' | 'rose' | 'slate' | 'indigo';

const BADGE_TONES: Record<BadgeTone, string> = {
  green: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  amber: 'bg-amber-50 text-amber-800 ring-amber-600/20',
  rose: 'bg-rose-50 text-rose-700 ring-rose-600/20',
  slate: 'bg-slate-100 text-slate-700 ring-slate-500/20',
  indigo: 'bg-indigo-50 text-indigo-700 ring-indigo-600/20',
};

export function Badge({ tone, children }: { tone: BadgeTone; children: ReactNode }) {
  return (
    <span
      className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium ring-1 ring-inset ${BADGE_TONES[tone]}`}
    >
      {children}
    </span>
  );
}

const ASSET_TONES: Record<AssetStatus, BadgeTone> = {
  AVAILABLE: 'green',
  LOANED: 'indigo',
  ARCHIVED: 'slate',
};
const LOAN_TONES: Record<LoanStatus, BadgeTone> = { ACTIVE: 'indigo', OVERDUE: 'rose', RETURNED: 'slate' };

export function AssetStatusBadge({ status }: { status: AssetStatus }) {
  return <Badge tone={ASSET_TONES[status]}>{ASSET_STATUS_LABELS[status]}</Badge>;
}

export function LoanStatusBadge({ status }: { status: LoanStatus }) {
  return <Badge tone={LOAN_TONES[status]}>{LOAN_STATUS_LABELS[status]}</Badge>;
}
