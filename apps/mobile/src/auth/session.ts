/**
 * Token handling for the mobile app (DISCUSSION.md D-06). The access token lives in
 * memory only; the rotating refresh token is kept in secure storage. Nothing here
 * imports React Native, so the logic is unit-tested with Vitest.
 */

export interface TokenPair {
  accessToken: string;
  /** ISO 8601 UTC timestamp. */
  accessTokenExpiresAt: string;
  refreshToken: string;
}

export interface RefreshTokenStore {
  read(): Promise<string | null>;
  write(token: string): Promise<void>;
  clear(): Promise<void>;
}

/** Exchanges a refresh token for a new pair. Returns null when the server rejects it (expired, revoked, reused). */
export type RefreshFn = (refreshToken: string) => Promise<TokenPair | null>;

/** Refresh this long before expiry so a request never leaves with a token that expires in flight. */
export const EXPIRY_SKEW_MS = 30_000;

export class Session {
  private accessToken: string | null = null;
  private expiresAtMs = 0;
  private inflight: Promise<string | null> | null = null;
  private readonly listeners = new Set<(signedIn: boolean) => void>();

  constructor(
    private readonly store: RefreshTokenStore,
    private readonly refresh: RefreshFn,
    private readonly now: () => number = Date.now,
  ) {}

  /** Stores a pair returned by OTP verification. */
  async signIn(pair: TokenPair): Promise<void> {
    await this.store.write(pair.refreshToken);
    this.setAccess(pair);
    this.emit(true);
  }

  /** Forgets the tokens locally. The caller revokes the refresh token on the server first, if it can. */
  async signOut(): Promise<void> {
    this.accessToken = null;
    this.expiresAtMs = 0;
    await this.store.clear();
    this.emit(false);
  }

  /** The stored refresh token, for the logout call. */
  readRefreshToken(): Promise<string | null> {
    return this.store.read();
  }

  /**
   * A valid access token, refreshing it if needed; null when signed out.
   * Concurrent callers share one refresh, because the server rotates the token
   * and treats a second use of the old one as reuse.
   */
  async getAccessToken(): Promise<string | null> {
    if (this.accessToken && this.now() < this.expiresAtMs - EXPIRY_SKEW_MS) {
      return this.accessToken;
    }
    return this.forceRefresh();
  }

  /** Refreshes even if the current token looks valid (e.g. after a 401). */
  forceRefresh(): Promise<string | null> {
    this.inflight ??= this.doRefresh().finally(() => {
      this.inflight = null;
    });
    return this.inflight;
  }

  /** Called with true on sign-in and false when the session ends, including a rejected refresh. */
  subscribe(listener: (signedIn: boolean) => void): () => void {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  }

  private async doRefresh(): Promise<string | null> {
    const stored = await this.store.read();
    if (!stored) {
      this.accessToken = null;
      return null;
    }

    let pair: TokenPair | null;
    try {
      pair = await this.refresh(stored);
    } catch (error) {
      // Network failure: keep the refresh token so the user stays signed in when back online.
      this.accessToken = null;
      throw error;
    }

    if (!pair) {
      await this.signOut();
      return null;
    }

    await this.store.write(pair.refreshToken);
    this.setAccess(pair);
    return pair.accessToken;
  }

  private setAccess(pair: TokenPair) {
    const expires = Date.parse(pair.accessTokenExpiresAt);
    if (Number.isNaN(expires)) {
      throw new Error('accessTokenExpiresAt is not a valid timestamp');
    }
    this.accessToken = pair.accessToken;
    this.expiresAtMs = expires;
  }

  private emit(signedIn: boolean) {
    this.listeners.forEach((listener) => listener(signedIn));
  }
}
