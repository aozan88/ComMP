import Constants from 'expo-constants';
import { createApiClient } from '@commp/api-client';
import { getTheme } from '@commp/ui-tokens';

const extra = (Constants.expoConfig?.extra ?? {}) as { product?: string; apiUrl?: string };

export const theme = getTheme(extra.product);
export const apiUrl = extra.apiUrl ?? '';
export const api = createApiClient(apiUrl);
