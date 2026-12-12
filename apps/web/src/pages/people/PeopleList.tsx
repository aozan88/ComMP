import { unwrap, type FollowUpOptions, type PersonListItem } from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { api } from '../../api';
import { formatDate, t, todayIso } from '../../i18n';
import { useSession } from '../../session';
import { choiceLabel, errorText } from './util';

export function PeopleList() {
  const { can } = useSession();
  const navigate = useNavigate();
  const [people, setPeople] = useState<PersonListItem[] | null>(null);
  const [options, setOptions] = useState<FollowUpOptions | null>(null);
  const [search, setSearch] = useState('');
  const [engagement, setEngagement] = useState('');
  const [dueOnly, setDueOnly] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);

  const load = useCallback(async (term: string, eng: string, due: boolean) => {
    try {
      setPeople(
        unwrap(
          await api.GET('/api/people', {
            params: { query: { search: term || undefined, engagement: eng || undefined, dueOnly: due || undefined } },
          }),
        ),
      );
      setError(null);
    } catch (err) {
      setError(errorText(err));
    }
  }, []);

  useEffect(() => {
    api.GET('/api/people').then((r) => setPeople(unwrap(r)), (err: unknown) => setError(errorText(err)));
    api.GET('/api/people/follow-up-options').then((r) => setOptions(unwrap(r)), () => undefined);
  }, []);

  return (
    <>
      <div className="row">
        <h1>{t.peopleNav}</h1>
        {can('People.Update') && !creating && <button onClick={() => setCreating(true)}>{t.newPerson}</button>}
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {creating && (
        <CreatePerson
          onCancel={() => setCreating(false)}
          onCreated={(id) => void navigate(`/admin/people/${id}`)}
          onError={(e) => setError(e)}
        />
      )}
      <form
        className="row filters"
        onSubmit={(e) => {
          e.preventDefault();
          void load(search, engagement, dueOnly);
        }}
      >
        <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t.search} aria-label={t.search} />
        <select value={engagement} onChange={(e) => setEngagement(e.target.value)} aria-label={t.engagement}>
          <option value="">
            {t.engagement}: {t.all}
          </option>
          {options?.engagement.map((c) => (
            <option key={c.key} value={c.key}>
              {c.label}
            </option>
          ))}
        </select>
        <label className="inline">
          <input type="checkbox" checked={dueOnly} onChange={(e) => setDueOnly(e.target.checked)} />
          {t.dueOnly}
        </label>
        <button>{t.search}</button>
      </form>
      {people === null && !error && <p className="muted">{t.loading}</p>}
      {people && (
        <table className="table">
          <thead>
            <tr>
              <th>{t.people}</th>
              <th>{t.relationships}</th>
              <th>{t.engagement}</th>
              <th>{t.nextFollowUp}</th>
              <th>{t.responsible}</th>
            </tr>
          </thead>
          <tbody>
            {people.map((p) => (
              <tr key={p.id}>
                <td>
                  <Link to={`/admin/people/${p.id}`}>{p.displayName}</Link>
                </td>
                <td className="small">{p.relationships.length > 0 ? p.relationships.join(', ') : t.noRelationship}</td>
                <td>{choiceLabel(options?.engagement, p.engagement)}</td>
                <td className={p.nextFollowUpOn && p.nextFollowUpOn <= todayIso() ? 'due' : undefined}>
                  {p.nextFollowUpOn ? formatDate(p.nextFollowUpOn) : '—'}
                </td>
                <td className="small">{p.responsibleName ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {people && (
        <p className="muted small">
          {people.length} {t.people_count}
        </p>
      )}
    </>
  );
}

function CreatePerson({
  onCancel,
  onCreated,
  onError,
}: {
  onCancel: () => void;
  onCreated: (id: string) => void;
  onError: (message: string) => void;
}) {
  const [givenName, setGivenName] = useState('');
  const [familyName, setFamilyName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [source, setSource] = useState('');
  const [ack, setAck] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    try {
      const card = unwrap(
        await api.POST('/api/people', {
          body: {
            givenName,
            familyName,
            preferredLanguage: null,
            email: email || null,
            phone: phone || null,
            branchId: null,
            source: source || null,
            firstContactOn: null,
            privacyNoticeAcknowledged: ack,
          },
        }),
      );
      onCreated(card.id);
    } catch (err) {
      onError(errorText(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="card stack" onSubmit={(e) => void submit(e)}>
      <h2>{t.newPerson}</h2>
      <div className="grid2">
        <label>
          {t.givenName}
          <input required value={givenName} onChange={(e) => setGivenName(e.target.value)} />
        </label>
        <label>
          {t.familyName}
          <input required value={familyName} onChange={(e) => setFamilyName(e.target.value)} />
        </label>
        <label>
          {t.email}
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label>
          {t.phone}
          <input type="tel" value={phone} onChange={(e) => setPhone(e.target.value)} />
        </label>
        <label>
          {t.source}
          <input value={source} onChange={(e) => setSource(e.target.value)} />
        </label>
      </div>
      <label className="inline">
        <input type="checkbox" checked={ack} onChange={(e) => setAck(e.target.checked)} />
        {t.privacyAckGiven}
      </label>
      <div className="row start">
        <button disabled={busy}>{t.create}</button>
        <button type="button" className="secondary" onClick={onCancel}>
          {t.cancel}
        </button>
      </div>
    </form>
  );
}
