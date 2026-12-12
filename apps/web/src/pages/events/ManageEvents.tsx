import {
  eventTypes,
  eventVisibilities,
  registrationModes,
  unwrap,
  type EventRegistration,
  type EventSummary,
  type OrganizationStructure,
  type PersonListItem,
} from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { api } from '../../api';
import { formatDateTime, t } from '../../i18n';
import { useSession } from '../../session';
import { errorText } from '../people/util';

export function ManageEvents() {
  const { can } = useSession();
  const [events, setEvents] = useState<EventSummary[] | null>(null);
  const [org, setOrg] = useState<OrganizationStructure | null>(null);
  const [selected, setSelected] = useState<EventSummary | null>(null);
  const [registrations, setRegistrations] = useState<EventRegistration[]>([]);
  const [people, setPeople] = useState<PersonListItem[]>([]);
  const [creating, setCreating] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadEvents = useCallback(async () => {
    try {
      setEvents(unwrap(await api.GET('/api/manage/events')));
    } catch (err) {
      setError(errorText(err));
    }
  }, []);

  const open = useCallback(async (e: EventSummary) => {
    setSelected(e);
    try {
      setRegistrations(unwrap(await api.GET('/api/manage/events/{eventId}/registrations', { params: { path: { eventId: e.id } } })));
      setError(null);
    } catch (err) {
      setError(errorText(err));
    }
  }, []);

  useEffect(() => {
    api.GET('/api/manage/events').then((r) => setEvents(unwrap(r)), (err: unknown) => setError(errorText(err)));
    api.GET('/api/organization').then((r) => setOrg(unwrap(r)), () => undefined);
  }, []);

  useEffect(() => {
    if (!can('People.Read')) return;
    api.GET('/api/people').then((r) => setPeople(unwrap(r)), () => undefined);
  }, [can]);

  async function act(call: () => Promise<{ response: Response; error?: unknown; data?: unknown }>) {
    try {
      unwrap(await call());
      if (selected) await open(selected);
      await loadEvents();
    } catch (err) {
      setError(errorText(err));
    }
  }

  const path = selected ? { params: { path: { eventId: selected.id } } } : null;

  return (
    <>
      <div className="row">
        <h1>{t.manageEvents}</h1>
        {!creating && <button onClick={() => setCreating(true)}>{t.newEvent}</button>}
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {creating && org && (
        <EventForm
          org={org}
          onCancel={() => setCreating(false)}
          onSaved={() => {
            setCreating(false);
            void loadEvents();
          }}
          onError={setError}
        />
      )}
      <div className="split">
        <section className="card">
          <h2>{t.events}</h2>
          <ul className="plain">
            {events?.map((e) => (
              <li key={e.id}>
                <button className={`link${selected?.id === e.id ? ' selected' : ''}`} onClick={() => void open(e)}>
                  {e.title}
                </button>
                <div className="small muted">
                  {formatDateTime(e.startsAtUtc)} · {t.eventStatus[e.status]} · {e.confirmedCount}
                  {e.capacity ? `/${e.capacity}` : ''}
                </div>
              </li>
            ))}
          </ul>
        </section>
        <section className="card">
          {!selected || !path ? (
            <p className="muted">{t.selectEvent}</p>
          ) : (
            <>
              <h2>{selected.title}</h2>
              <p className="small muted">
                {t.eventType[selected.type]} · {t.visibilityLabel[selected.visibility]} · {t.modeLabel[selected.registrationMode]} ·{' '}
                {selected.subOrganizationName ?? selected.branchName ?? t.organization}
              </p>
              <h3>{t.registrations}</h3>
              {registrations.length === 0 && <p className="muted small">{t.noRegistrations}</p>}
              <table className="table">
                <tbody>
                  {registrations.map((r) => (
                    <tr key={r.id}>
                      <td>
                        {r.personName}
                        <div className="small muted">{r.relationships.length > 0 ? r.relationships.join(', ') : t.noRelationship}</div>
                      </td>
                      <td>
                        <span className="badge">{t.registrationStatus[r.status]}</span>
                      </td>
                      <td className="actions">
                        {['Requested', 'Waitlisted', 'Declined'].includes(r.status) && (
                          <>
                            <button
                              onClick={() =>
                                void act(() =>
                                  api.POST('/api/manage/events/{eventId}/registrations/{registrationId}/approve', {
                                    params: { path: { eventId: selected.id, registrationId: r.id } },
                                    body: { grantRelationship: null },
                                  }),
                                )
                              }
                            >
                              {t.approve}
                            </button>
                            {r.relationships.length === 0 && can('People.Update') && (
                              <button
                                className="secondary"
                                onClick={() =>
                                  void act(() =>
                                    api.POST('/api/manage/events/{eventId}/registrations/{registrationId}/approve', {
                                      params: { path: { eventId: selected.id, registrationId: r.id } },
                                      body: { grantRelationship: 'Attendant' },
                                    }),
                                  )
                                }
                              >
                                {t.approveAs}: Attendant
                              </button>
                            )}
                          </>
                        )}
                        {['Requested', 'Waitlisted', 'Confirmed'].includes(r.status) && (
                          <button
                            className="secondary"
                            onClick={() =>
                              void act(() =>
                                api.POST('/api/manage/events/{eventId}/registrations/{registrationId}/decline', {
                                  params: { path: { eventId: selected.id, registrationId: r.id } },
                                }),
                              )
                            }
                          >
                            {t.decline}
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {people.length > 0 && (
                <form
                  className="row start"
                  onSubmit={(e) => {
                    e.preventDefault();
                    const personId = new FormData(e.currentTarget).get('personId') as string;
                    if (personId) void act(() => api.POST('/api/manage/events/{eventId}/invitations', { ...path, body: { personId } }));
                  }}
                >
                  <select name="personId" aria-label={t.invite}>
                    <option value="">—</option>
                    {people
                      .filter((p) => !registrations.some((r) => r.personId === p.id))
                      .map((p) => (
                        <option key={p.id} value={p.id}>
                          {p.displayName}
                        </option>
                      ))}
                  </select>
                  <button className="secondary">{t.invite}</button>
                </form>
              )}
              {selected.status === 'Draft' && (
                <button
                  onClick={() =>
                    void act(() =>
                      api.PUT('/api/manage/events/{eventId}', {
                        ...path,
                        body: {
                          type: selected.type,
                          title: selected.title,
                          description: selected.description,
                          location: selected.location,
                          startsAtUtc: selected.startsAtUtc,
                          endsAtUtc: selected.endsAtUtc,
                          visibility: selected.visibility,
                          registrationMode: selected.registrationMode,
                          capacity: selected.capacity,
                          branchId: selected.branchId,
                          subOrganizationId: selected.subOrganizationId,
                          courseId: selected.courseId,
                          publish: true,
                        },
                      }),
                    )
                  }
                >
                  {t.publish}
                </button>
              )}
            </>
          )}
        </section>
      </div>
    </>
  );
}

function EventForm({
  org,
  onSaved,
  onCancel,
  onError,
}: {
  org: OrganizationStructure;
  onSaved: () => void;
  onCancel: () => void;
  onError: (message: string) => void;
}) {
  const [placement, setPlacement] = useState(org.branches[0] ? `b:${org.branches[0].id}` : `o:${org.id}`);

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const [kind, id = null] = placement.split(':');
    const capacity = f.get('capacity') as string;
    try {
      unwrap(
        await api.POST('/api/manage/events', {
          body: {
            type: f.get('type') as string,
            title: f.get('title') as string,
            description: (f.get('description') as string) || null,
            location: (f.get('location') as string) || null,
            startsAtUtc: new Date(f.get('startsAt') as string).toISOString(),
            endsAtUtc: null,
            visibility: f.get('visibility') as string,
            registrationMode: f.get('mode') as string,
            capacity: capacity ? Number(capacity) : null,
            branchId: kind === 'b' ? id : null,
            subOrganizationId: kind === 's' ? id : null,
            courseId: null,
            publish: f.get('publish') === 'on',
          },
        }),
      );
      onSaved();
    } catch (err) {
      onError(errorText(err));
    }
  }

  return (
    <form className="card stack" onSubmit={(e) => void submit(e)}>
      <h2>{t.newEvent}</h2>
      <div className="grid2">
        <label>
          {t.title}
          <input name="title" required />
        </label>
        <label>
          {t.type}
          <select name="type">
            {eventTypes.map((x) => (
              <option key={x} value={x}>
                {t.eventType[x]}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.startsAt}
          <input name="startsAt" type="datetime-local" required />
        </label>
        <label>
          {t.location}
          <input name="location" />
        </label>
        <label>
          {t.scope}
          <select value={placement} onChange={(e) => setPlacement(e.target.value)}>
            {org.branches.map((b) => (
              <option key={b.id} value={`b:${b.id}`}>
                {t.branch}: {b.name}
              </option>
            ))}
            {org.subOrganizations.map((s) => (
              <option key={s.id} value={`s:${s.id}`}>
                {t.subOrganization}: {s.name}
              </option>
            ))}
            <option value={`o:${org.id}`}>
              {t.organization}: {org.name}
            </option>
          </select>
        </label>
        <label>
          {t.visibility}
          <select name="visibility">
            {eventVisibilities.map((x) => (
              <option key={x} value={x}>
                {t.visibilityLabel[x]}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.registrationMode}
          <select name="mode">
            {registrationModes.map((x) => (
              <option key={x} value={x}>
                {t.modeLabel[x]}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.capacity}
          <input name="capacity" type="number" min={1} />
        </label>
      </div>
      <label>
        {t.description}
        <textarea name="description" rows={2} />
      </label>
      <label className="inline">
        <input name="publish" type="checkbox" defaultChecked />
        {t.publishNow}
      </label>
      <div className="row start">
        <button>{t.create}</button>
        <button type="button" className="secondary" onClick={onCancel}>
          {t.cancel}
        </button>
      </div>
    </form>
  );
}
