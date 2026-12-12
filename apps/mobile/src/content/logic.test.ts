import type { PublicContent } from '@commp/api-client';
import { describe, expect, it } from 'vitest';
import { aspectRatio, mediaUrl, orderFeed, safeExternalUrl } from './logic';

const unit = { key: 'af', name: 'Aktiffelsefe', subOrganizationId: null, primary: '#1F3A5F', onPrimary: '#FFFFFF', accent: '#C9A227' };
const item = (id: string, kind: string, publishedAtUtc: string): PublicContent => ({
  id,
  kind,
  unit,
  title: id,
  body: null,
  language: 'tr',
  category: null,
  quote: null,
  quoteAuthor: null,
  sourceCredit: null,
  ctaLabel: null,
  ctaUrl: null,
  eventId: null,
  image: null,
  publishedAtUtc,
});

describe('content logic', () => {
  it('puts the newest daily quote first, then the rest newest first', () => {
    const feed = orderFeed([
      item('old-quote', 'DailyQuote', '2026-12-10T06:00:00Z'),
      item('promo', 'EventPromo', '2026-12-11T09:00:00Z'),
      item('quote', 'DailyQuote', '2026-12-12T06:00:00Z'),
      item('prompt', 'Prompt', '2026-12-12T08:00:00Z'),
    ]);
    expect(feed.quote?.id).toBe('quote');
    expect(feed.rest.map((c) => c.id)).toEqual(['prompt', 'promo', 'old-quote']);
  });

  it('handles a feed without a daily quote', () => {
    expect(orderFeed([item('a', 'Article', '2026-12-12T08:00:00Z')]).quote).toBeNull();
  });

  it('joins only API-relative media paths with the API base URL', () => {
    expect(mediaUrl('http://10.0.2.2:5080', '/api/media/abc/public')).toBe('http://10.0.2.2:5080/api/media/abc/public');
    expect(mediaUrl('http://10.0.2.2:5080', 'https://cdn.example.test/x.jpg')).toBeNull();
    expect(mediaUrl('http://10.0.2.2:5080', '//evil.example.test/x.jpg')).toBeNull();
  });

  it('opens only http(s) call-to-action links', () => {
    expect(safeExternalUrl('https://af.example.test/seminer')).toBe('https://af.example.test/seminer');
    expect(safeExternalUrl('javascript:alert(1)')).toBeNull();
    expect(safeExternalUrl('intent://x#Intent;end')).toBeNull();
    expect(safeExternalUrl('not a url')).toBeNull();
    expect(safeExternalUrl(null)).toBeNull();
  });

  it('derives the image aspect ratio', () => {
    expect(aspectRatio(1080, 1350)).toBeCloseTo(0.8);
    expect(aspectRatio('0', 10)).toBeCloseTo(16 / 9);
  });
});
