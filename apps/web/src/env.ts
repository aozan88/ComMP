import { getTheme } from '@commp/ui-tokens';

/** The product this web build serves; a build never talks to the other product's API. */
export const theme = getTheme(import.meta.env.VITE_COMMP_PRODUCT);

export const apiUrl: string = import.meta.env.VITE_API_URL ?? '';
if (!apiUrl) {
  throw new Error('VITE_API_URL is not set. Run Vite with --mode af or --mode budox.');
}
