/**
 * Theme tokens per product (DISCUSSION.md D-05). Web and mobile both read these,
 * so a product looks the same on every surface. Colors are placeholders until
 * each organization supplies its brand guide; no logos or trademarks are used.
 */
export type ProductKey = 'af' | 'budox';

export interface ProductTheme {
  key: ProductKey;
  productId: 'ComMP.AF' | 'ComMP.Budox';
  displayName: string;
  tagline: string;
  colors: {
    primary: string;
    onPrimary: string;
    accent: string;
    background: string;
    surface: string;
    text: string;
    muted: string;
    success: string;
    danger: string;
  };
  radius: number;
  fontFamily: string;
}

export const themes: Record<ProductKey, ProductTheme> = {
  af: {
    key: 'af',
    productId: 'ComMP.AF',
    displayName: 'ComMP-AF',
    tagline: 'Topluluk, etkinlik ve gönüllülük tek yerde',
    colors: {
      primary: '#1F3A5F',
      onPrimary: '#FFFFFF',
      accent: '#C9A227',
      background: '#F6F4EE',
      surface: '#FFFFFF',
      text: '#1B1B1F',
      muted: '#5C6270',
      success: '#2E7D4F',
      danger: '#B3261E',
    },
    radius: 10,
    fontFamily: 'system-ui, -apple-system, "Segoe UI", Roboto, sans-serif',
  },
  budox: {
    key: 'budox',
    productId: 'ComMP.Budox',
    displayName: 'ComMP-Budox',
    tagline: 'Training, courses and community in one place',
    colors: {
      primary: '#B71C1C',
      onPrimary: '#FFFFFF',
      accent: '#212121',
      background: '#F5F5F5',
      surface: '#FFFFFF',
      text: '#121212',
      muted: '#5F5F5F',
      success: '#2E7D32',
      danger: '#C62828',
    },
    radius: 4,
    fontFamily: 'system-ui, -apple-system, "Segoe UI", Roboto, sans-serif',
  },
};

export function isProductKey(value: unknown): value is ProductKey {
  return value === 'af' || value === 'budox';
}

/** Resolves a product key; throws on anything else so a typo cannot fall back to another product. */
export function getTheme(key: string | undefined): ProductTheme {
  const normalized = key?.trim().toLowerCase();
  if (!isProductKey(normalized)) {
    throw new Error(`Unknown product "${key ?? ''}". Expected "af" or "budox".`);
  }
  return themes[normalized];
}
