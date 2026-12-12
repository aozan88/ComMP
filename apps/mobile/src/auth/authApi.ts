/**
 * Auth endpoints agreed with the backend slice B (D-06). Plain fetch because the
 * session needs them before the typed client can add a bearer token.
 */
import type { TokenPair } from './session';

export class AuthError extends Error {
  constructor(
    public readonly kind: 'invalid' | 'rateLimited' | 'server',
    public readonly status: number,
  ) {
    super(`Auth request failed (${kind}, HTTP ${status})`);
  }
}

function classify(status: number): AuthError {
  if (status === 429) return new AuthError('rateLimited', status);
  if (status === 400 || status === 401 || status === 403) return new AuthError('invalid', status);
  return new AuthError('server', status);
}

export function createAuthApi(baseUrl: string, fetchImpl: typeof fetch = fetch) {
  const post = (path: string, body: unknown) =>
    fetchImpl(`${baseUrl}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
      body: JSON.stringify(body),
    });

  return {
    /** Always succeeds for a well-formed contact; the server does not reveal whether an account exists. */
    async requestCode(contact: string): Promise<void> {
      const response = await post('/api/auth/otp/request', { contact });
      if (!response.ok) throw classify(response.status);
    },

    async verifyCode(contact: string, code: string): Promise<TokenPair> {
      const response = await post('/api/auth/otp/verify', { contact, code });
      if (!response.ok) throw classify(response.status);
      return (await response.json()) as TokenPair;
    },

    /** Null when the token is rejected (expired, revoked or reused); throws on network/server errors. */
    async refresh(refreshToken: string): Promise<TokenPair | null> {
      const response = await post('/api/auth/refresh', { refreshToken });
      if (response.status === 400 || response.status === 401) return null;
      if (!response.ok) throw classify(response.status);
      return (await response.json()) as TokenPair;
    },

    /** Best effort: the local sign-out happens even if this fails. */
    async logout(refreshToken: string): Promise<void> {
      await post('/api/auth/logout', { refreshToken }).catch(() => undefined);
    },
  };
}

export type AuthApi = ReturnType<typeof createAuthApi>;
