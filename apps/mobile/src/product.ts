import Constants from 'expo-constants';
import { getTheme } from '@commp/ui-tokens';
import { defaultLocale, translator } from './i18n';

const extra = (Constants.expoConfig?.extra ?? {}) as { product?: string; apiUrl?: string; demoTools?: boolean };

/** The product this build serves; the app never talks to the other product's API (O-1). */
export const theme = getTheme(extra.product);
export const apiUrl = (extra.apiUrl ?? '').replace(/\/+$/, '');
/** Development builds, or a demo build made with COMMP_DEMO_TOOLS=1 (dev OTP button). */
export const demoTools = __DEV__ || extra.demoTools === true;
export const locale = defaultLocale(theme.key);
export const t = translator(locale);

/** Organization time zone for rendering (storage is UTC); demo configuration per D-15. */
export const timeZone = theme.key === 'af' ? 'Europe/Istanbul' : 'Europe/Berlin';
