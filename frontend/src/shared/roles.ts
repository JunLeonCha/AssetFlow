import type { Role } from './api/types';

const ROLE_RANK: Record<Role, number> = { MEMBER: 0, MANAGER: 1, ADMIN: 2 };

/** Vrai si le rôle inclut les droits du rôle minimal demandé. Miroir de la règle côté API. */
export function hasRole(role: Role, minimum: Role): boolean {
  return ROLE_RANK[role] >= ROLE_RANK[minimum];
}
