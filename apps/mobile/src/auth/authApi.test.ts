import { describe, expect, it, vi } from 'vitest';
import { AuthError, createAuthApi } from './authApi';

const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });

const tokens = {
  accessToken: 'a',
  accessTokenExpiresAt: '2026-12-12T10:15:00Z',
  refreshToken: 'r',
  refreshTokenExpiresAt: '2027-01-11T10:00:00Z',
};

describe('authApi', () => {
  it('asks for the refresh token in the body (client: mobile)', async () => {
    const fetchImpl = vi.fn(async (_: Request) => json(200, tokens));
    const api = createAuthApi('http://api.test', fetchImpl as unknown as typeof fetch);

    const pair = await api.verifyCode('ayse@af.example.test', '123456');

    const request = fetchImpl.mock.calls[0]![0];
    expect(new URL(request.url).pathname).toBe('/api/auth/otp/verify');
    expect(await request.json()).toEqual({ contact: 'ayse@af.example.test', code: '123456', client: 'mobile' });
    expect(pair).toEqual({ accessToken: 'a', accessTokenExpiresAt: '2026-12-12T10:15:00Z', refreshToken: 'r' });
  });

  it('maps a rejected code and rate limiting to distinct errors', async () => {
    const api401 = createAuthApi('http://api.test', (async () => json(401, {})) as unknown as typeof fetch);
    const api429 = createAuthApi('http://api.test', (async () => json(429, {})) as unknown as typeof fetch);

    await expect(api401.verifyCode('x@y.test', '1')).rejects.toMatchObject({ kind: 'invalid' });
    await expect(api429.verifyCode('x@y.test', '1')).rejects.toMatchObject({ kind: 'rateLimited' });
  });

  it('treats a missing body refresh token as a server error, not a session', async () => {
    const api = createAuthApi('http://api.test', (async () => json(200, { ...tokens, refreshToken: null })) as unknown as typeof fetch);

    await expect(api.verifyCode('x@y.test', '1')).rejects.toBeInstanceOf(AuthError);
  });

  it('returns null from refresh when the token is rejected', async () => {
    const api = createAuthApi('http://api.test', (async () => json(401, {})) as unknown as typeof fetch);

    expect(await api.refresh('old')).toBeNull();
  });
});
