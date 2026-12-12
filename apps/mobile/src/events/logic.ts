/**
 * What a member can do with an event, decided from the event and the member's own
 * registration (slice D). The server enforces every rule again; this only picks the
 * button to show. Kept free of React Native so it is unit-tested.
 */
import type { EventSummary } from '@commp/api-client';

export type EventAction =
  | { kind: 'join'; waitlist: boolean }
  | { kind: 'request' }
  | { kind: 'accept' }
  | { kind: 'cancel' }
  | { kind: 'guestRequest' }
  | { kind: 'signIn' }
  | { kind: 'none'; reason: 'cancelled' | 'past' | 'declined' | 'inviteOnly' };

/** OpenAPI types int32 as number | string; the API sends numbers. */
export function toInt(value: number | string | null | undefined): number | null {
  if (value === null || value === undefined) return null;
  const n = typeof value === 'number' ? value : Number.parseInt(value, 10);
  return Number.isFinite(n) ? n : null;
}

export function eventAction(event: EventSummary, signedIn: boolean, nowMs: number = Date.now()): EventAction {
  if (event.status === 'Cancelled') return { kind: 'none', reason: 'cancelled' };
  if (Date.parse(event.endsAtUtc ?? event.startsAtUtc) < nowMs) return { kind: 'none', reason: 'past' };

  if (!signedIn) {
    const guestCanAsk = event.visibility === 'Public' && (event.registrationMode === 'Open' || event.registrationMode === 'RequestApproval');
    return guestCanAsk ? { kind: 'guestRequest' } : { kind: 'signIn' };
  }

  switch (event.myRegistrationStatus) {
    case 'Invited':
      return { kind: 'accept' };
    case 'Requested':
    case 'Confirmed':
    case 'Waitlisted':
      return { kind: 'cancel' };
    case 'Declined':
      return { kind: 'none', reason: 'declined' };
    default:
      break;
  }

  switch (event.registrationMode) {
    case 'RequestApproval':
      return { kind: 'request' };
    case 'InviteOnly':
      return { kind: 'none', reason: 'inviteOnly' };
    default:
      // Open and MemberOnly; for MemberOnly the server answers 403 to non-members.
      return { kind: 'join', waitlist: toInt(event.seatsLeft) === 0 };
  }
}

/** Upcoming first, then by start time. */
export function sortByStart<T extends { startsAtUtc: string }>(items: readonly T[]): T[] {
  return [...items].sort((a, b) => Date.parse(a.startsAtUtc) - Date.parse(b.startsAtUtc));
}

/** Date and time in the organization's time zone (storage is UTC). */
export function formatDateTime(iso: string, locale: string, timeZone: string): string {
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short', timeZone }).format(new Date(iso));
}

/** A calendar date (yyyy-mm-dd) without shifting it through a time zone. */
export function formatDate(isoDate: string, locale: string): string {
  const [y, m, d] = isoDate.split('-').map((part) => Number.parseInt(part, 10));
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(Date.UTC(y ?? 1970, (m ?? 1) - 1, d ?? 1)));
}

/** "15 Ara 2026 19:00 – 21:00" when start and end fall on the same local day. */
export function formatRange(startIso: string, endIso: string | null, locale: string, timeZone: string): string {
  const start = formatDateTime(startIso, locale, timeZone);
  if (!endIso) return start;
  const day = new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' });
  if (day.format(new Date(startIso)) === day.format(new Date(endIso))) {
    const time = new Intl.DateTimeFormat(locale, { timeStyle: 'short', timeZone }).format(new Date(endIso));
    return `${start} – ${time}`;
  }
  return `${start} – ${formatDateTime(endIso, locale, timeZone)}`;
}
