import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { authApi, session } from '../client';

type AuthStatus = 'restoring' | 'signedOut' | 'signedIn';

interface AuthContextValue {
  status: AuthStatus;
  requestCode(contact: string): Promise<void>;
  verifyCode(contact: string, code: string): Promise<void>;
  signOut(): Promise<void>;
  /** Development API only; null elsewhere. */
  devCode(contact: string): Promise<string | null>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>('restoring');

  useEffect(() => {
    const unsubscribe = session.subscribe((signedIn) => setStatus(signedIn ? 'signedIn' : 'signedOut'));
    // Restore: a stored refresh token becomes a fresh access token, or the user is a guest.
    session
      .getAccessToken()
      .then((token) => setStatus(token ? 'signedIn' : 'signedOut'))
      // Offline at start: treat as signed out for now; the token stays stored for the next attempt.
      .catch(() => setStatus('signedOut'));
    return unsubscribe;
  }, []);

  const requestCode = useCallback((contact: string) => authApi.requestCode(contact.trim()), []);

  const verifyCode = useCallback(async (contact: string, code: string) => {
    const pair = await authApi.verifyCode(contact.trim(), code.trim());
    await session.signIn(pair);
  }, []);

  const signOut = useCallback(async () => {
    const refreshToken = await session.readRefreshToken();
    if (refreshToken) await authApi.logout(refreshToken);
    await session.signOut();
  }, []);

  const devCode = useCallback((contact: string) => authApi.devCode(contact.trim()), []);

  const value = useMemo(
    () => ({ status, requestCode, verifyCode, signOut, devCode }),
    [status, requestCode, verifyCode, signOut, devCode],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext);
  if (!value) throw new Error('useAuth must be used inside AuthProvider');
  return value;
}
