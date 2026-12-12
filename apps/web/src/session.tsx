import { unwrap, type Me } from '@commp/api-client';
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api, refreshSession, signOut as apiSignOut, verifyCode } from './api';

interface Session {
  me: Me | null;
  ready: boolean;
  signIn(contact: string, code: string): Promise<void>;
  signOut(): Promise<void>;
  switchBranch(branchId: string): Promise<void>;
  reload(): Promise<void>;
  can(permission: string): boolean;
}

const SessionContext = createContext<Session | null>(null);

async function loadMe(): Promise<Me> {
  return unwrap(await api.GET('/api/me'));
}

export function SessionProvider({ children }: { children: ReactNode }) {
  const [me, setMe] = useState<Me | null>(null);
  const [ready, setReady] = useState(false);

  useEffect(() => {
    let cancelled = false;
    refreshSession()
      .then(async (ok) => (ok ? loadMe() : null))
      .catch(() => null)
      .then((value) => {
        if (!cancelled) {
          setMe(value);
          setReady(true);
        }
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const signIn = useCallback(async (contact: string, code: string) => {
    await verifyCode(contact, code);
    setMe(await loadMe());
  }, []);

  const signOut = useCallback(async () => {
    await apiSignOut();
    setMe(null);
  }, []);

  const switchBranch = useCallback(async (branchId: string) => {
    setMe(unwrap(await api.PUT('/api/me/context', { body: { branchId } })));
  }, []);

  const reload = useCallback(async () => setMe(await loadMe()), []);

  const value = useMemo<Session>(
    () => ({
      me,
      ready,
      signIn,
      signOut,
      switchBranch,
      reload,
      can: (permission) => me?.permissionsInActiveBranch.includes(permission) ?? false,
    }),
    [me, ready, signIn, signOut, switchBranch, reload],
  );

  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

export function useSession(): Session {
  const session = useContext(SessionContext);
  if (!session) {
    throw new Error('useSession must be used inside SessionProvider');
  }
  return session;
}
