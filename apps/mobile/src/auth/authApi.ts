/**
 * Auth endpoints from slice B (D-06), on the generated client. This client has no
 * bearer middleware: the session uses it to obtain tokens in the first place.
 */
import { createApiClient, type TokenResponse } from '@commp/api-client';
import type { TokenPair } from './session';

/** Tells the API to return the refresh token in the body instead of a browser cookie. */
const CLIENT = 'mobile';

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

function toPair(tokens: TokenResponse | undefined, status: number): TokenPair {
  if (!tokens?.refreshToken) throw new AuthError('server', status);
  return { accessToken: tokens.accessToken, accessTokenExpiresAt: tokens.accessTokenExpiresAt, refreshToken: tokens.refreshToken };
}

export function createAuthApi(baseUrl: string, fetchImpl?: typeof fetch) {
  const client = createApiClient(baseUrl, fetchImpl);

  return {
    /** Always 202 for a well-formed contact; the server does not reveal whether an account exists. */
    async requestCode(contact: string): Promise<void> {
      const { response } = await client.POST('/api/auth/otp/request', { body: { contact } });
      if (!response.ok) throw classify(response.status);
    },

    async verifyCode(contact: string, code: string): Promise<TokenPair> {
      const { data, response } = await client.POST('/api/auth/otp/verify', { body: { contact, code, client: CLIENT } });
      if (!response.ok) throw classify(response.status);
      return toPair(data, response.status);
    },

    /** Null when the token is rejected (expired, revoked or reused); throws on network/server errors. */
    async refresh(refreshToken: string): Promise<TokenPair | null> {
      const { data, response } = await client.POST('/api/auth/refresh', { body: { refreshToken, client: CLIENT } });
      if (response.status === 400 || response.status === 401) return null;
      if (!response.ok) throw classify(response.status);
      return toPair(data, response.status);
    },

    /** Best effort: the local sign-out happens even if this fails. */
    async logout(refreshToken: string): Promise<void> {
      await client.POST('/api/auth/logout', { body: { refreshToken, client: CLIENT } }).catch(() => undefined);
    },

    /**
     * Development API only (not in OpenAPI, 404 elsewhere): the latest code sent to a
     * contact, so a demo on a phone does not need the API console.
     */
    async devCode(contact: string): Promise<string | null> {
      const doFetch = fetchImpl ?? fetch;
      const response = await doFetch(`${baseUrl}/api/dev/otp?contact=${encodeURIComponent(contact)}`);
      if (!response.ok) return null;
      const body = (await response.json()) as { code?: string };
      return body.code ?? null;
    },
  };
}

export type AuthApi = ReturnType<typeof createAuthApi>;
