import { describe, expect, it, vi } from 'vitest';
import { EXPIRY_SKEW_MS, Session, type RefreshTokenStore, type TokenPair } from './session';

function memoryStore(initial: string | null = null): RefreshTokenStore & { value: string | null } {
  return {
    value: initial,
    async read() {
      return this.value;
    },
    async write(token) {
      this.value = token;
    },
    async clear() {
      this.value = null;
    },
  };
}

const t0 = Date.parse('2026-12-12T10:00:00Z');
const pair = (n: number, expiresInMs = 15 * 60_000): TokenPair => ({
  accessToken: `access-${n}`,
  accessTokenExpiresAt: new Date(t0 + expiresInMs).toISOString(),
  refreshToken: `refresh-${n}`,
});

describe('Session', () => {
  it('returns the access token from sign-in while it is valid', async () => {
    const store = memoryStore();
    const refresh = vi.fn();
    const session = new Session(store, refresh, () => t0);

    await session.signIn(pair(1));

    expect(await session.getAccessToken()).toBe('access-1');
    expect(store.value).toBe('refresh-1');
    expect(refresh).not.toHaveBeenCalled();
  });

  it('refreshes shortly before expiry and stores the rotated refresh token', async () => {
    let now = t0;
    const store = memoryStore();
    const refresh = vi.fn(async () => pair(2));
    const session = new Session(store, refresh, () => now);
    await session.signIn(pair(1, 60_000));

    now = t0 + 60_000 - EXPIRY_SKEW_MS + 1;

    expect(await session.getAccessToken()).toBe('access-2');
    expect(refresh).toHaveBeenCalledWith('refresh-1');
    expect(store.value).toBe('refresh-2');
  });

  it('shares one refresh between concurrent callers (the server rotates tokens)', async () => {
    const store = memoryStore('refresh-0');
    const refresh = vi.fn(async () => pair(1));
    const session = new Session(store, refresh, () => t0);

    const tokens = await Promise.all([session.getAccessToken(), session.getAccessToken(), session.getAccessToken()]);

    expect(tokens).toEqual(['access-1', 'access-1', 'access-1']);
    expect(refresh).toHaveBeenCalledTimes(1);
  });

  it('signs out when the server rejects the refresh token', async () => {
    const store = memoryStore('refresh-0');
    const session = new Session(store, async () => null, () => t0);
    const listener = vi.fn();
    session.subscribe(listener);

    expect(await session.getAccessToken()).toBeNull();
    expect(store.value).toBeNull();
    expect(listener).toHaveBeenCalledWith(false);
  });

  it('keeps the refresh token when the network fails', async () => {
    const store = memoryStore('refresh-0');
    const session = new Session(store, async () => {
      throw new Error('offline');
    }, () => t0);

    await expect(session.getAccessToken()).rejects.toThrow('offline');
    expect(store.value).toBe('refresh-0');
  });

  it('returns null without calling the server when no refresh token is stored', async () => {
    const refresh = vi.fn();
    const session = new Session(memoryStore(), refresh, () => t0);

    expect(await session.getAccessToken()).toBeNull();
    expect(refresh).not.toHaveBeenCalled();
  });
});
