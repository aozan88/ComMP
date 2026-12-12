import type { RefreshTokenStore } from './session';

/**
 * Web preview of the mobile app (expo start --web) only. expo-secure-store has no web
 * implementation, and tokens must not go to localStorage (D-06), so the refresh token
 * lives in memory and a page reload signs the user out.
 */
export function secureRefreshTokenStore(_productKey: string): RefreshTokenStore {
  let value: string | null = null;
  return {
    read: async () => value,
    write: async (token) => {
      value = token;
    },
    clear: async () => {
      value = null;
    },
  };
}
