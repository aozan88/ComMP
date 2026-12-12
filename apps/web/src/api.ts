import { createApiClient, unwrap, webClientHeader, type TokenResponse } from '@commp/api-client';
import { apiUrl } from './env';

/**
 * Web session (D-06): the access token lives only in memory; the refresh token is an httpOnly
 * cookie the browser sends to /api/auth with the X-Commp-Client header. Nothing in localStorage.
 */
let accessToken: string | null = null;
let expiresAt = 0;
let refreshing: Promise<boolean> | null = null;

export const api = createApiClient(apiUrl, undefined, { credentials: 'include' });

api.use({
  async onRequest({ request }) {
    if (request.url.includes('/api/auth/')) {
      return request;
    }
    if (accessToken && Date.now() > expiresAt - 30_000) {
      await refreshSession();
    }
    if (accessToken) {
      request.headers.set('Authorization', `Bearer ${accessToken}`);
    }
    return request;
  },
});

function store(tokens: TokenResponse) {
  accessToken = tokens.accessToken;
  expiresAt = Date.parse(tokens.accessTokenExpiresAt);
}

export function hasSession(): boolean {
  return accessToken !== null;
}

export async function requestCode(contact: string): Promise<void> {
  unwrap(await api.POST('/api/auth/otp/request', { body: { contact } }));
}

export async function verifyCode(contact: string, code: string): Promise<void> {
  store(unwrap(await api.POST('/api/auth/otp/verify', { body: { contact, code, client: 'web' } })));
}

/** Uses the refresh cookie to get a new access token. Returns false when there is no session. */
export function refreshSession(): Promise<boolean> {
  refreshing ??= (async () => {
    try {
      const result = await api.POST('/api/auth/refresh', { body: { refreshToken: null, client: 'web' }, headers: webClientHeader });
      if (!result.response.ok || !result.data) {
        accessToken = null;
        return false;
      }
      store(result.data);
      return true;
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

export async function signOut(): Promise<void> {
  try {
    await api.POST('/api/auth/logout', { body: { refreshToken: null, client: 'web' }, headers: webClientHeader });
  } finally {
    accessToken = null;
    expiresAt = 0;
  }
}
