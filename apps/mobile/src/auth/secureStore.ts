import * as SecureStore from 'expo-secure-store';
import type { RefreshTokenStore } from './session';

/** Refresh token in the OS keystore (D-06), one key per product so AF and Budox builds never share it. */
export function secureRefreshTokenStore(productKey: string): RefreshTokenStore {
  const key = `commp.${productKey}.refreshToken`;
  return {
    read: () => SecureStore.getItemAsync(key),
    write: (token) => SecureStore.setItemAsync(key, token),
    clear: () => SecureStore.deleteItemAsync(key),
  };
}
