import type { ConfigContext, ExpoConfig } from 'expo/config';
import { getTheme } from '@commp/ui-tokens';

/**
 * One app per product (DISCUSSION.md D-16). COMMP_PRODUCT=af|budox chooses name,
 * package id, theme and API URL. Only public values go into `extra`: never secrets.
 */
const product = getTheme(process.env.COMMP_PRODUCT ?? 'af');

// A phone reaches the API through the PC's LAN address (e.g. http://192.168.1.20:5080).
// Without COMMP_API_URL the Android emulator's host alias is used.
const defaultApiUrl = product.key === 'af' ? 'http://10.0.2.2:5080' : 'http://10.0.2.2:5081';
const apiUrl = process.env.COMMP_API_URL ?? defaultApiUrl;

// EAS sets EAS_BUILD_PROFILE. Release builds (every profile except development-*) talk
// to a hosted API: Android release builds refuse plain HTTP, so require an https URL.
const profile = process.env.EAS_BUILD_PROFILE ?? '';
if (profile && !profile.startsWith('development') && !apiUrl.startsWith('https://')) {
  throw new Error(`EAS profile "${profile}" needs COMMP_API_URL=https://... (got "${apiUrl}").`);
}

export default ({ config }: ConfigContext): ExpoConfig => ({
  ...config,
  name: product.displayName,
  slug: `commp-${product.key}`,
  scheme: `commp-${product.key}`,
  version: '0.1.0',
  orientation: 'portrait',
  userInterfaceStyle: 'light',
  backgroundColor: product.colors.background,
  ios: { bundleIdentifier: `org.commp.${product.key}` },
  // Development builds are debug builds, which allow plain HTTP to the local API.
  android: { package: `org.commp.${product.key}`, versionCode: Number(process.env.COMMP_VERSION_CODE ?? 1) },
  plugins: ['expo-router', 'expo-secure-store'],
  extra: {
    product: product.key,
    apiUrl,
    // Shows the "fetch dev code" button outside development builds, for a hosted demo API
    // that exposes the Development-only /api/dev/otp. Never set for real data.
    demoTools: process.env.COMMP_DEMO_TOOLS === '1',
    // One EAS project per product (D-16); set EAS_PROJECT_ID for the product being built.
    ...(process.env.EAS_PROJECT_ID ? { eas: { projectId: process.env.EAS_PROJECT_ID } } : {}),
  },
});
