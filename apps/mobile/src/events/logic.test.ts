import type { EventSummary } from '@commp/api-client';
import { describe, expect, it } from 'vitest';
import { eventAction, formatDate, formatDateTime, formatRange, sortByStart, toInt } from './logic';

const now = Date.parse('2026-12-12T10:00:00Z');
const base: EventSummary = {
  id: 'e1',
  type: 'seminar',
  title: 'Felsefe semineri',
  description: null,
  location: null,
  startsAtUtc: '2026-12-20T16:00:00Z',
  endsAtUtc: '2026-12-20T18:00:00Z',
  visibility: 'Public',
  registrationMode: 'Open',
  capacity: 30,
  confirmedCount: 10,
  seatsLeft: 20,
  status: 'Published',
  branchId: null,
  branchName: null,
  subOrganizationId: null,
  subOrganizationName: null,
  courseId: null,
  courseTitle: null,
  myRegistrationStatus: null,
};
const ev = (patch: Partial<EventSummary>): EventSummary => ({ ...base, ...patch });

describe('eventAction', () => {
  it('lets a guest ask to join a public event, and asks them to sign in otherwise', () => {
    expect(eventAction(base, false, now)).toEqual({ kind: 'guestRequest' });
    expect(eventAction(ev({ registrationMode: 'RequestApproval' }), false, now)).toEqual({ kind: 'guestRequest' });
    expect(eventAction(ev({ registrationMode: 'MemberOnly' }), false, now)).toEqual({ kind: 'signIn' });
    expect(eventAction(ev({ visibility: 'Referral', registrationMode: 'InviteOnly' }), false, now)).toEqual({ kind: 'signIn' });
  });

  it('maps the registration mode for a member without a registration', () => {
    expect(eventAction(base, true, now)).toEqual({ kind: 'join', waitlist: false });
    expect(eventAction(ev({ seatsLeft: 0 }), true, now)).toEqual({ kind: 'join', waitlist: true });
    expect(eventAction(ev({ registrationMode: 'RequestApproval' }), true, now)).toEqual({ kind: 'request' });
    expect(eventAction(ev({ registrationMode: 'InviteOnly' }), true, now)).toEqual({ kind: 'none', reason: 'inviteOnly' });
    expect(eventAction(ev({ myRegistrationStatus: 'Cancelled' }), true, now)).toEqual({ kind: 'join', waitlist: false });
  });

  it('offers accept for an invitation and cancel for an existing place', () => {
    expect(eventAction(ev({ visibility: 'Referral', registrationMode: 'InviteOnly', myRegistrationStatus: 'Invited' }), true, now)).toEqual({ kind: 'accept' });
    for (const status of ['Requested', 'Confirmed', 'Waitlisted']) {
      expect(eventAction(ev({ myRegistrationStatus: status }), true, now)).toEqual({ kind: 'cancel' });
    }
    expect(eventAction(ev({ myRegistrationStatus: 'Declined' }), true, now)).toEqual({ kind: 'none', reason: 'declined' });
  });

  it('offers nothing for cancelled or past events', () => {
    expect(eventAction(ev({ status: 'Cancelled' }), true, now)).toEqual({ kind: 'none', reason: 'cancelled' });
    expect(eventAction(ev({ startsAtUtc: '2026-12-01T10:00:00Z', endsAtUtc: null }), true, now)).toEqual({ kind: 'none', reason: 'past' });
  });
});

describe('formatting', () => {
  it('renders UTC in the organization time zone', () => {
    expect(formatDateTime('2026-12-20T16:00:00Z', 'tr', 'Europe/Istanbul')).toContain('19:00');
    expect(formatDateTime('2026-12-20T16:00:00Z', 'de', 'Europe/Berlin')).toContain('17:00');
  });

  it('shortens a same-day range to the end time', () => {
    const same = formatRange('2026-12-20T16:00:00Z', '2026-12-20T18:00:00Z', 'tr', 'Europe/Istanbul');
    expect(same).toMatch(/19:00 – 21:00$/);
    const overnight = formatRange('2026-12-20T20:00:00Z', '2026-12-21T08:00:00Z', 'tr', 'Europe/Istanbul');
    expect(overnight.split('2026').length).toBe(3);
  });

  it('keeps calendar dates on the same day', () => {
    expect(formatDate('2027-01-05', 'de')).toContain('05.01.2027');
  });

  it('parses int32 values sent as numbers or strings', () => {
    expect(toInt(3)).toBe(3);
    expect(toInt('4')).toBe(4);
    expect(toInt(null)).toBeNull();
  });

  it('sorts by start time', () => {
    const a = ev({ id: 'a', startsAtUtc: '2026-12-21T10:00:00Z' });
    const b = ev({ id: 'b', startsAtUtc: '2026-12-20T10:00:00Z' });
    expect(sortByStart([a, b]).map((e) => e.id)).toEqual(['b', 'a']);
  });
});
