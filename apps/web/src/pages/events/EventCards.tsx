import { unwrap, type EventSummary } from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { api } from '../../api';
import { formatDateTime, t } from '../../i18n';
import { useSession } from '../../session';
import { errorText } from '../people/util';

function canJoin(e: EventSummary): boolean {
  if (e.myRegistrationStatus === 'Invited') return true;
  const free = !e.myRegistrationStatus || e.myRegistrationStatus === 'Cancelled';
  return free && e.registrationMode !== 'InviteOnly' && e.visibility !== 'Referral';
}

/** Events the visitor may see: public ones for guests, more for signed-in people (EVT-02). */
export function EventCards() {
  const { me, ready } = useSession();
  const [events, setEvents] = useState<EventSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setEvents(unwrap(await api.GET('/api/events')));
    } catch (err) {
      setError(errorText(err));
    }
  }, []);

  useEffect(() => {
    if (!ready) return;
    api.GET('/api/events').then((r) => setEvents(unwrap(r)), (err: unknown) => setError(errorText(err)));
  }, [ready, me?.personId]);

  async function act(call: () => Promise<{ response: Response; error?: unknown; data?: unknown }>) {
    try {
      unwrap(await call());
      setError(null);
      await load();
    } catch (err) {
      setError(errorText(err));
    }
  }

  return (
    <section>
      <h2>{t.upcomingEvents}</h2>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {events?.length === 0 && <p className="muted">{t.noEvents}</p>}
      <div className="event-grid">
        {events?.map((e) => (
          <article key={e.id} className="card event">
            <div className="small muted">
              <span className="badge">{t.eventType[e.type] ?? e.type}</span> {formatDateTime(e.startsAtUtc)}
              {e.location ? ` · ${e.location}` : ''}
            </div>
            <h3>{e.title}</h3>
            {e.description && <p className="small">{e.description}</p>}
            <div className="small muted">
              {t.visibilityLabel[e.visibility]} · {t.modeLabel[e.registrationMode]}
              {e.seatsLeft !== null && ` · ${Number(e.seatsLeft) > 0 ? `${e.seatsLeft} ${t.seatsLeft}` : t.full}`}
              {e.subOrganizationName ? ` · ${e.subOrganizationName}` : e.branchName ? ` · ${e.branchName}` : ''}
            </div>
            {me ? (
              <div className="row start">
                {e.myRegistrationStatus && <span className="badge role">{t.registrationStatus[e.myRegistrationStatus]}</span>}
                {canJoin(e) && (
                  <button onClick={() => void act(() => api.POST('/api/events/{eventId}/registrations', { params: { path: { eventId: e.id } } }))}>
                    {e.myRegistrationStatus === 'Invited' ? t.acceptInvitation : e.registrationMode === 'RequestApproval' ? t.requestToJoin : t.register}
                  </button>
                )}
                {e.myRegistrationStatus && ['Requested', 'Confirmed', 'Waitlisted', 'Invited'].includes(e.myRegistrationStatus) && (
                  <button
                    className="secondary"
                    onClick={() => void act(() => api.DELETE('/api/events/{eventId}/registrations/me', { params: { path: { eventId: e.id } } }))}
                  >
                    {t.cancelRegistration}
                  </button>
                )}
              </div>
            ) : (
              e.registrationMode !== 'InviteOnly' && e.registrationMode !== 'MemberOnly' && <GuestRequest eventId={e.id} />
            )}
          </article>
        ))}
      </div>
    </section>
  );
}

function GuestRequest({ eventId }: { eventId: string }) {
  const [open, setOpen] = useState(false);
  const [givenName, setGivenName] = useState('');
  const [familyName, setFamilyName] = useState('');
  const [contact, setContact] = useState('');
  const [ack, setAck] = useState(false);
  const [state, setState] = useState<'idle' | 'sent' | string>('idle');

  async function submit(e: FormEvent) {
    e.preventDefault();
    const isEmail = contact.includes('@');
    try {
      unwrap(
        await api.POST('/api/events/{eventId}/guest-requests', {
          params: { path: { eventId } },
          body: { givenName, familyName, email: isEmail ? contact : null, phone: isEmail ? null : contact, privacyNoticeAcknowledged: ack },
        }),
      );
      setState('sent');
    } catch (err) {
      setState(errorText(err));
    }
  }

  if (state === 'sent') return <p className="ok-text small">{t.guestRequestSent}</p>;
  if (!open)
    return (
      <button className="secondary" onClick={() => setOpen(true)}>
        {t.requestToJoin}
      </button>
    );
  return (
    <form className="stack" onSubmit={(e) => void submit(e)}>
      <p className="small muted">{t.guestRequestTitle}</p>
      <div className="grid2">
        <label>
          {t.givenName}
          <input required value={givenName} onChange={(e) => setGivenName(e.target.value)} />
        </label>
        <label>
          {t.familyName}
          <input required value={familyName} onChange={(e) => setFamilyName(e.target.value)} />
        </label>
      </div>
      <label>
        {t.contactLabel}
        <input required value={contact} onChange={(e) => setContact(e.target.value)} />
      </label>
      <label className="inline">
        <input type="checkbox" required checked={ack} onChange={(e) => setAck(e.target.checked)} />
        {t.privacyAckLabel}
      </label>
      {state !== 'idle' && <p className="error small">{state}</p>}
      <div>
        <button>{t.requestToJoin}</button>
      </div>
    </form>
  );
}
