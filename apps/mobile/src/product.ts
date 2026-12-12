import Constants from 'expo-constants';
import { getTheme } from '@commp/ui-tokens';
import { defaultLocale, translator } from './i18n';

const extra = (Constants.expoConfig?.extra ?? {}) as { product?: string; apiUrl?: string; demoInbox?: boolean };

/** The product this build serves; the app never talks to the other product's API (O-1). */
export const theme = getTheme(extra.product);
export const apiUrl = (extra.apiUrl ?? '').replace(/\/+$/, '');
/** The dev OTP button exists only in development builds; /api/dev/otp is Development-only (D-06). */
export const demoTools = __DEV__;
/** Hosted demo builds only: link to <origin>/demo/inbox, where testers read their sign-in code. */
export const demoInboxUrl = !__DEV__ && extra.demoInbox === true ? `${apiUrl}/demo/inbox` : null;
export const locale = defaultLocale(theme.key);
export const t = translator(locale);

/** Organization time zone for rendering (storage is UTC); demo configuration per D-15. */
export const timeZone = theme.key === 'af' ? 'Europe/Istanbul' : 'Europe/Berlin';
