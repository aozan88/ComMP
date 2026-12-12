import Constants from 'expo-constants';
import { getTheme } from '@commp/ui-tokens';
import { defaultLocale, translator } from './i18n';

const extra = (Constants.expoConfig?.extra ?? {}) as { product?: string; apiUrl?: string };

/** The product this build serves; the app never talks to the other product's API (O-1). */
export const theme = getTheme(extra.product);
export const apiUrl = (extra.apiUrl ?? '').replace(/\/+$/, '');
export const locale = defaultLocale(theme.key);
export const t = translator(locale);
