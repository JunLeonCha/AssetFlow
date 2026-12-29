import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { apiFetch, onUnauthorized } from '../../shared/api/client';
import type { Profile } from '../../shared/api/types';
import { AuthContext, type AuthContextValue, type AuthStatus } from './authStore';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [profile, setProfile] = useState<Profile | null>(null);
  const [status, setStatus] = useState<AuthStatus>('loading');

  // Au démarrage, la session du cookie (si elle existe) est reconnue par l'API.
  useEffect(() => {
    let active = true;

    apiFetch<Profile>('/auth/me').then(
      (current) => {
        if (active) {
          setProfile(current);
          setStatus('authenticated');
        }
      },
      () => {
        if (active) {
          setProfile(null);
          setStatus('anonymous');
        }
      },
    );

    return () => {
      active = false;
    };
  }, []);

  // Une session expirée pendant l'utilisation renvoie l'utilisateur à la connexion.
  useEffect(() => {
    onUnauthorized(() => {
      setProfile(null);
      setStatus('anonymous');
    });

    return () => onUnauthorized(null);
  }, []);

  const signIn = useCallback((next: Profile) => {
    setProfile(next);
    setStatus('authenticated');
  }, []);

  const signOut = useCallback(async () => {
    try {
      await apiFetch<void>('/auth/logout', { method: 'POST' });
    } catch {
      // Même si l'appel échoue, la session locale doit être fermée.
    } finally {
      setProfile(null);
      setStatus('anonymous');
    }
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({ profile, status, signIn, signOut }),
    [profile, status, signIn, signOut],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
