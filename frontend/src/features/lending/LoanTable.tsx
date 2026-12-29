import type { ReactNode } from 'react';
import { Link } from 'react-router';
import type { Loan, LoanStatusFilter } from '../../shared/api/types';
import { formatDate } from '../../shared/format';
import { LoanStatusBadge } from '../../shared/ui/primitives';
import { LOAN_TABS } from './loanFilters';

interface LoanTableProps {
  loans: Loan[];
  showBorrower?: boolean;
  renderActions?: (loan: Loan) => ReactNode;
}

export function LoanTable({ loans, showBorrower = false, renderActions }: LoanTableProps) {
  return (
    <div className="overflow-x-auto rounded-lg bg-white shadow-sm ring-1 ring-slate-200">
      <table className="min-w-full divide-y divide-slate-200 text-sm">
        <caption className="sr-only">Liste des emprunts</caption>
        <thead className="bg-slate-50 text-left text-slate-600">
          <tr>
            <th scope="col" className="px-4 py-3 font-medium">
              Actif
            </th>
            {showBorrower && (
              <th scope="col" className="px-4 py-3 font-medium">
                Emprunteur
              </th>
            )}
            <th scope="col" className="px-4 py-3 font-medium">
              Sorti le
            </th>
            <th scope="col" className="px-4 py-3 font-medium">
              Échéance
            </th>
            <th scope="col" className="px-4 py-3 font-medium">
              Retourné le
            </th>
            <th scope="col" className="px-4 py-3 font-medium">
              Statut
            </th>
            {renderActions && (
              <th scope="col" className="px-4 py-3 font-medium">
                <span className="sr-only">Actions</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100">
          {loans.map((loan) => (
            <tr key={loan.id} className="hover:bg-slate-50">
              <td className="px-4 py-3">
                <Link
                  className="font-mono text-indigo-700 hover:underline"
                  to={`/inventaire/${loan.assetId}`}
                >
                  {loan.assetInventoryCode}
                </Link>
                <span className="block text-slate-600">{loan.assetName}</span>
              </td>
              {showBorrower && <td className="px-4 py-3">{loan.borrowerName}</td>}
              <td className="px-4 py-3">{formatDate(loan.checkedOutAt)}</td>
              <td className="px-4 py-3">{formatDate(loan.dueAt)}</td>
              <td className="px-4 py-3">{formatDate(loan.returnedAt)}</td>
              <td className="px-4 py-3">
                <LoanStatusBadge status={loan.status} />
              </td>
              {renderActions && <td className="px-4 py-3 text-right">{renderActions(loan)}</td>}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

/** Onglets de filtre par état. Les liens gardent l'état dans l'URL, donc la vue est partageable. */
export function LoanStatusTabs({ basePath, active }: { basePath: string; active: LoanStatusFilter }) {
  return (
    <nav aria-label="Filtrer par état" className="flex flex-wrap gap-2">
      {LOAN_TABS.map((tab) => {
        const isActive = tab.value === active;
        return (
          <Link
            key={tab.value}
            to={`${basePath}?statut=${tab.value}`}
            aria-current={isActive ? 'page' : undefined}
            className={`rounded-full px-3 py-1 text-sm font-medium ${
              isActive
                ? 'bg-indigo-600 text-white'
                : 'bg-white text-slate-700 ring-1 ring-inset ring-slate-300 hover:bg-slate-50'
            }`}
          >
            {tab.label}
          </Link>
        );
      })}
    </nav>
  );
}
