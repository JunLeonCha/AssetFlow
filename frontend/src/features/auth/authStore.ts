import { createContext, useContext } from 'react';
import type { Profile } from '../../shared/api/types';

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous';

export interface AuthContextValue {
  profile: Profile | null;
  status: AuthStatus;
  signIn: (profile: Profile) => void;
  signOut: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext);
  if (!value) {
    throw new Error('useAuth doit être utilisé à l’intérieur de AuthProvider.');
  }

  return value;
}
