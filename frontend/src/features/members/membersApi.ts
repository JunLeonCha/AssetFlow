import { apiFetch } from '../../shared/api/client';
import { buildQuery } from '../../shared/api/query';
import type { Member, Page, Role } from '../../shared/api/types';

export interface CreateMemberBody {
  email: string;
  displayName: string;
  password: string;
  role: Role;
}

export const membersApi = {
  list: (query: { page: number; pageSize: number }, signal?: AbortSignal) =>
    apiFetch<Page<Member>>(`/members${buildQuery(query)}`, { signal }),

  create: (body: CreateMemberBody) => apiFetch<Member>('/members', { method: 'POST', body }),

  changeRole: (userId: string, role: Role) =>
    apiFetch<Member>(`/members/${userId}`, { method: 'PATCH', body: { role } }),
};
