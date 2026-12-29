// Miroir du contrat JSON de l'API (enums en MAJUSCULES, dates ISO 8601).

export type Role = 'MEMBER' | 'MANAGER' | 'ADMIN';
export type AssetStatus = 'AVAILABLE' | 'LOANED' | 'ARCHIVED';
export type LoanStatus = 'ACTIVE' | 'OVERDUE' | 'RETURNED';
export type LoanStatusFilter = 'ALL' | LoanStatus;

export type ReservationStatus = 'ACTIVE' | 'EXPIRED' | 'FULFILLED' | 'CANCELLED';
export type ReservationStatusFilter = 'ALL' | ReservationStatus;

export type NotificationKind =
  'LOAN_STARTED' | 'LOAN_OVERDUE' | 'RESERVATION_CREATED' | 'RESERVATION_CANCELLED' | 'RESERVATION_STARTING';

export interface Reservation {
  id: string;
  assetId: string;
  assetInventoryCode: string;
  assetName: string;
  borrowerId: string;
  borrowerName: string;
  startsOn: string;
  endsOn: string;
  createdAt: string;
  cancelledAt: string | null;
  fulfilledByLoanId: string | null;
  status: ReservationStatus;
}

export interface Notification {
  id: string;
  kind: NotificationKind;
  message: string;
  createdAt: string;
  readAt: string | null;
}

export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface Profile {
  id: string;
  email: string;
  displayName: string;
  role: Role;
  organizationId: string;
  organizationName: string;
}

export interface Member {
  userId: string;
  email: string;
  displayName: string;
  role: Role;
  joinedAt: string;
}

export interface CurrentLoan {
  loanId: string;
  borrowerId: string;
  borrowerName: string;
  checkedOutAt: string;
  dueAt: string | null;
  isOverdue: boolean;
}

export interface Asset {
  id: string;
  inventoryCode: string;
  name: string;
  category: string | null;
  serialNumber: string | null;
  status: AssetStatus;
  archivedAt: string | null;
  createdAt: string;
  currentLoan: CurrentLoan | null;
}

export interface Loan {
  id: string;
  assetId: string;
  assetInventoryCode: string;
  assetName: string;
  borrowerId: string;
  borrowerName: string;
  checkedOutAt: string;
  dueAt: string | null;
  returnedAt: string | null;
  status: LoanStatus;
}
