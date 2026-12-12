/** Feed ordering and link handling for the app feed (slice F). */
import type { PublicContent } from '@commp/api-client';

/** The newest daily quote leads the home screen (demo step 1); everything else follows, newest first. */
export function orderFeed(items: readonly PublicContent[]): { quote: PublicContent | null; rest: PublicContent[] } {
  const newestFirst = [...items].sort((a, b) => Date.parse(b.publishedAtUtc) - Date.parse(a.publishedAtUtc));
  const quote = newestFirst.find((c) => c.kind === 'DailyQuote') ?? null;
  return { quote, rest: newestFirst.filter((c) => c !== quote) };
}

/** Image URLs are API-relative (/api/media/...); only those are joined with this product's API. */
export function mediaUrl(apiUrl: string, url: string): string | null {
  if (url.startsWith('/') && !url.startsWith('//')) return `${apiUrl}${url}`;
  return null;
}

/** A call-to-action opens only http(s) links; anything else (javascript:, intent:, file:) is ignored. */
export function safeExternalUrl(url: string | null | undefined): string | null {
  if (!url) return null;
  try {
    const parsed = new URL(url);
    return parsed.protocol === 'https:' || parsed.protocol === 'http:' ? parsed.toString() : null;
  } catch {
    return null;
  }
}

/** OpenAPI types int32 as number | string. */
export function aspectRatio(width: number | string, height: number | string): number {
  const w = Number(width);
  const h = Number(height);
  return w > 0 && h > 0 ? w / h : 16 / 9;
}
