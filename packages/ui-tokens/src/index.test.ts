import { describe, expect, it } from 'vitest';
import { getTheme, themes } from './index';

const hex = /^#[0-9A-F]{6}$/;

function luminance(color: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(color.slice(i, i + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  }) as [number, number, number];
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrast(a: string, b: string): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [number, number];
  return (hi + 0.05) / (lo + 0.05);
}

describe('ui-tokens', () => {
  it('resolves each product', () => {
    expect(getTheme('af').productId).toBe('ComMP.AF');
    expect(getTheme(' BUDOX ').productId).toBe('ComMP.Budox');
  });

  it('rejects unknown products instead of falling back', () => {
    expect(() => getTheme('gea')).toThrow();
    expect(() => getTheme(undefined)).toThrow();
  });

  it.each(Object.values(themes))('$key colors are valid and readable', (theme) => {
    Object.values(theme.colors).forEach((c) => expect(c).toMatch(hex));
    expect(contrast(theme.colors.primary, theme.colors.onPrimary)).toBeGreaterThanOrEqual(4.5);
    expect(contrast(theme.colors.text, theme.colors.background)).toBeGreaterThanOrEqual(4.5);
    expect(contrast(theme.colors.muted, theme.colors.surface)).toBeGreaterThanOrEqual(4.5);
  });
});
