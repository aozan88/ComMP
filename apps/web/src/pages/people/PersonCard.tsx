import { unwrap, type FollowUp, type FollowUpOptions, type PersonCard as Card, type Privacy } from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router';
import { api } from '../../api';
import { formatDate, formatDateTime, money, t, todayIso } from '../../i18n';
import { choiceLabel, errorText } from './util';

export function PersonCard() {
  const { personId = '' } = useParams();
  const [card, setCard] = useState<Card | null>(null);
  const [history, setHistory] = useState<FollowUp[]>([]);
  const [options, setOptions] = useState<FollowUpOptions | null>(null);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(async () => {
    try {
      const path = { params: { path: { personId } } };
      setCard(unwrap(await api.GET('/api/people/{personId}', path)));
      setHistory(unwrap(await api.GET('/api/people/{personId}/follow-ups', path)));
      setError(null);
    } catch (err) {
      setError(errorText(err));
    }
  }, [personId]);

  useEffect(() => {
    const path = { params: { path: { personId } } };
    api.GET('/api/people/{personId}', path).then((r) => setCard(unwrap(r)), (err: unknown) => setError(errorText(err)));
    api.GET('/api/people/{personId}/follow-ups', path).then((r) => setHistory(unwrap(r)), () => undefined);
    api.GET('/api/people/follow-up-options').then((r) => setOptions(unwrap(r)), () => undefined);
  }, [personId]);

  return (
    <>
      <p className="small">
        <Link to="/admin/people">← {t.back}</Link>
      </p>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {!card && !error && <p className="muted">{t.loading}</p>}
      {card && (
        <>
          <h1>{card.displayName}</h1>
          <div className="split">
            <div className="stack">
              <section className="card">
                <h2>{t.contacts}</h2>
                <ul className="plain">
                  {card.contacts.map((c) => (
                    <li key={`${c.kind}:${c.value}`}>
                      <span className="badge">{c.kind === 'Email' ? t.email : t.phone}</span> {c.value}
                    </li>
                  ))}
                </ul>
                <h3>{t.relationships}</h3>
                {card.relationships.length === 0 ? (
                  <p className="muted small">{t.noRelationship}</p>
                ) : (
                  <ul className="plain">
                    {card.relationships.map((r) => (
                      <li key={r.id}>
                        <span className="badge">{r.type}</span> {r.unitName}
                        {r.defaultBranchName ? ` · ${r.defaultBranchName}` : ''}
                      </li>
                    ))}
                  </ul>
                )}
              </section>
              <Tracking card={card} options={options} onSaved={setCard} onError={setError} />
              <PrivacyPanel card={card} options={options} onChanged={(p) => setCard({ ...card, privacy: p })} onError={setError} />
              {card.paymentSummary && (
                <section className="card">
                  <h2>{t.paymentSummary}</h2>
                  {card.paymentSummary.lines.length === 0 ? (
                    <p className="muted small">{t.noObligations}</p>
                  ) : (
                    <ul className="plain">
                      {card.paymentSummary.lines.map((l) => (
                        <li key={`${l.purposeName}-${l.currency}`}>
                          <strong>{l.purposeName}</strong>: {t.outstanding} {money(l.outstanding, l.currency)} · {l.openObligations} {t.openObligations}
                          {Number(l.overdueObligations) > 0 && (
                            <span className="error">
                              {' '}
                              · {l.overdueObligations} {t.overdue}
                            </span>
                          )}
                        </li>
                      ))}
                    </ul>
                  )}
                </section>
              )}
            </div>
            <div className="stack">
              {card.capabilities.canWriteFollowUp && options && (
                <QuickFollowUp personId={card.id} options={options} onSaved={() => void reload()} onError={setError} />
              )}
              <History
                personId={card.id}
                items={history}
                options={options}
                canReadRestricted={card.capabilities.canReadRestrictedNotes}
                onError={setError}
              />
            </div>
          </div>
        </>
      )}
    </>
  );
}

function Tracking({
  card,
  options,
  onSaved,
  onError,
}: {
  card: Card;
  options: FollowUpOptions | null;
  onSaved: (card: Card) => void;
  onError: (message: string) => void;
}) {
  const [editing, setEditing] = useState(false);
  const [source, setSource] = useState(card.source ?? '');
  const [firstContact, setFirstContact] = useState(card.firstContactOn ?? '');
  const [next, setNext] = useState(card.nextFollowUpOn ?? '');

  async function save(e: FormEvent) {
    e.preventDefault();
    try {
      onSaved(
        unwrap(
          await api.PUT('/api/people/{personId}/tracking', {
            params: { path: { personId: card.id } },
            body: {
              source: source || null,
              firstContactOn: firstContact || null,
              responsiblePersonId: card.responsiblePersonId,
              nextFollowUpOn: next || null,
            },
          }),
        ),
      );
      setEditing(false);
    } catch (err) {
      onError(errorText(err));
    }
  }

  return (
    <section className="card">
      <div className="row">
        <h2>{t.details}</h2>
        {card.capabilities.canUpdate && !editing && (
          <button className="secondary" onClick={() => setEditing(true)}>
            {t.edit}
          </button>
        )}
      </div>
      {editing ? (
        <form className="stack" onSubmit={(e) => void save(e)}>
          <label>
            {t.source}
            <input value={source} onChange={(e) => setSource(e.target.value)} />
          </label>
          <label>
            {t.firstContact}
            <input type="date" value={firstContact} onChange={(e) => setFirstContact(e.target.value)} />
          </label>
          <label>
            {t.nextFollowUp}
            <input type="date" value={next} onChange={(e) => setNext(e.target.value)} />
          </label>
          <div className="row start">
            <button>{t.save}</button>
            <button type="button" className="secondary" onClick={() => setEditing(false)}>
              {t.cancel}
            </button>
          </div>
        </form>
      ) : (
        <dl>
          <dt>{t.registeredAt}</dt>
          <dd>{card.registeredBranchName ?? '—'}</dd>
          <dt>{t.source}</dt>
          <dd>{card.source ?? '—'}</dd>
          <dt>{t.firstContact}</dt>
          <dd>{card.firstContactOn ? formatDate(card.firstContactOn) : '—'}</dd>
          <dt>{t.responsible}</dt>
          <dd>{card.responsibleName ?? '—'}</dd>
          <dt>{t.nextFollowUp}</dt>
          <dd>{card.nextFollowUpOn ? formatDate(card.nextFollowUpOn) : '—'}</dd>
          <dt>{t.lastFollowUp}</dt>
          <dd>{card.lastFollowUpAtUtc ? formatDateTime(card.lastFollowUpAtUtc) : '—'}</dd>
          <dt>{t.engagement}</dt>
          <dd>{choiceLabel(options?.engagement, card.engagement)}</dd>
          <dt>{t.tendency}</dt>
          <dd>{choiceLabel(options?.participationTendency, card.participationTendency)}</dd>
          <dt>{t.stage}</dt>
          <dd>{choiceLabel(options?.developmentStage, card.developmentStage)}</dd>
        </dl>
      )}
    </section>
  );
}

function PrivacyPanel({
  card,
  options,
  onChanged,
  onError,
}: {
  card: Card;
  options: FollowUpOptions | null;
  onChanged: (privacy: Privacy) => void;
  onError: (message: string) => void;
}) {
  const [purpose, setPurpose] = useState('');
  const path = { params: { path: { personId: card.id } } };
  const p = card.privacy;

  async function run(call: () => Promise<{ data?: Privacy; error?: unknown; response: Response }>) {
    try {
      onChanged(unwrap(await call()));
    } catch (err) {
      onError(errorText(err));
    }
  }

  const active = new Set(p.consents.filter((c) => !c.withdrawnAtUtc).map((c) => c.purpose));
  return (
    <section className="card">
      <h2>{t.privacyNotice}</h2>
      <p className="small">
        {p.acknowledgedAtUtc ? (
          <span className="ok-text">
            {t.acknowledged} ({p.acknowledgedVersion}, {formatDateTime(p.acknowledgedAtUtc)})
          </span>
        ) : (
          <span className="muted">{t.notAcknowledged}</span>
        )}
      </p>
      {card.capabilities.canUpdate && p.acknowledgedVersion !== p.currentNoticeVersion && (
        <button className="secondary" onClick={() => void run(() => api.POST('/api/people/{personId}/privacy-acknowledgements', path))}>
          {t.recordAck}
        </button>
      )}
      <h3>{t.consents}</h3>
      <ul className="plain">
        {p.consents.map((c) => (
          <li key={c.id} className="row">
            <span className={c.withdrawnAtUtc ? 'muted' : undefined}>
              {choiceLabel(options?.consentPurposes, c.purpose)} · {formatDateTime(c.givenAtUtc)}
              {c.withdrawnAtUtc ? ` · ${t.withdrawn}` : ''}
            </span>
            {card.capabilities.canUpdate && !c.withdrawnAtUtc && (
              <button
                className="link"
                onClick={() =>
                  void run(() =>
                    api.DELETE('/api/people/{personId}/consents/{consentId}', { params: { path: { personId: card.id, consentId: c.id } } }),
                  )
                }
              >
                {t.withdraw}
              </button>
            )}
          </li>
        ))}
      </ul>
      {card.capabilities.canUpdate && (
        <form
          className="row start"
          onSubmit={(e) => {
            e.preventDefault();
            if (purpose) void run(() => api.POST('/api/people/{personId}/consents', { ...path, body: { purpose } }));
          }}
        >
          <select value={purpose} onChange={(e) => setPurpose(e.target.value)} aria-label={t.consents}>
            <option value="">—</option>
            {options?.consentPurposes
              .filter((c) => !active.has(c.key))
              .map((c) => (
                <option key={c.key} value={c.key}>
                  {c.label}
                </option>
              ))}
          </select>
          <button className="secondary">{t.giveConsent}</button>
        </form>
      )}
    </section>
  );
}

function Select({
  label,
  value,
  onChange,
  choices,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  choices: { key: string; label: string }[];
}) {
  return (
    <label>
      {label}
      <select value={value} onChange={(e) => onChange(e.target.value)}>
        <option value="">—</option>
        {choices.map((c) => (
          <option key={c.key} value={c.key}>
            {c.label}
          </option>
        ))}
      </select>
    </label>
  );
}

function QuickFollowUp({
  personId,
  options,
  onSaved,
  onError,
}: {
  personId: string;
  options: FollowUpOptions;
  onSaved: () => void;
  onError: (message: string) => void;
}) {
  const [contactedOn, setContactedOn] = useState(todayIso());
  const [engagement, setEngagement] = useState('');
  const [tendency, setTendency] = useState('');
  const [stage, setStage] = useState('');
  const [action, setAction] = useState('');
  const [observations, setObservations] = useState<string[]>([]);
  const [next, setNext] = useState('');
  const [summary, setSummary] = useState<string | null>(null);
  const [privateNote, setPrivateNote] = useState('');
  const [notice, setNotice] = useState<string | null>(null);

  const selections = {
    contactedOn,
    engagement: engagement || null,
    participationTendency: tendency || null,
    developmentStage: stage || null,
    action: action || null,
    observations,
    nextFollowUpOn: next || null,
  };

  async function suggest() {
    try {
      const preview = unwrap(
        await api.POST('/api/people/{personId}/follow-ups/preview', { params: { path: { personId } }, body: selections }),
      );
      setSummary(preview.summary);
      setNotice(null);
    } catch (err) {
      onError(errorText(err));
    }
  }

  async function save(e: FormEvent) {
    e.preventDefault();
    if (!summary) return;
    try {
      unwrap(
        await api.POST('/api/people/{personId}/follow-ups', {
          params: { path: { personId } },
          body: { ...selections, summary, privateNote: privateNote || null },
        }),
      );
      setSummary(null);
      setPrivateNote('');
      setObservations([]);
      setNotice(t.saved);
      onSaved();
    } catch (err) {
      onError(errorText(err));
    }
  }

  return (
    <form className="card stack" onSubmit={(e) => void save(e)}>
      <h2>{t.quickFollowUp}</h2>
      <div className="grid2">
        <label>
          {t.contactedOn}
          <input type="date" required value={contactedOn} onChange={(e) => setContactedOn(e.target.value)} />
        </label>
        <label>
          {t.nextFollowUp}
          <input type="date" value={next} min={contactedOn} onChange={(e) => setNext(e.target.value)} />
        </label>
        <Select label={t.engagement} value={engagement} onChange={setEngagement} choices={options.engagement} />
        <Select label={t.tendency} value={tendency} onChange={setTendency} choices={options.participationTendency} />
        <Select label={t.stage} value={stage} onChange={setStage} choices={options.developmentStage} />
        <Select label={t.nextAction} value={action} onChange={setAction} choices={options.action} />
      </div>
      <fieldset className="chips">
        <legend>{t.observations}</legend>
        {options.observations.map((o) => (
          <label key={o.key} className="inline">
            <input
              type="checkbox"
              checked={observations.includes(o.key)}
              onChange={(e) => setObservations(e.target.checked ? [...observations, o.key] : observations.filter((x) => x !== o.key))}
            />
            {o.label}
          </label>
        ))}
      </fieldset>
      <div className="row start">
        <button type="button" className="secondary" onClick={() => void suggest()}>
          {t.suggestNote}
        </button>
        {notice && <span className="ok-text">{notice}</span>}
      </div>
      {summary !== null && (
        <>
          <label>
            {t.suggestedNote}
            <textarea rows={4} value={summary} onChange={(e) => setSummary(e.target.value)} required />
          </label>
          <p className="muted small">{t.noteHint}</p>
          <label>
            {t.privateNote}
            <textarea rows={2} value={privateNote} onChange={(e) => setPrivateNote(e.target.value)} />
          </label>
          <p className="muted small">{t.privateNoteHint}</p>
          <div>
            <button disabled={!summary.trim()}>{t.save}</button>
          </div>
        </>
      )}
    </form>
  );
}

function History({
  personId,
  items,
  options,
  canReadRestricted,
  onError,
}: {
  personId: string;
  items: FollowUp[];
  options: FollowUpOptions | null;
  canReadRestricted: boolean;
  onError: (message: string) => void;
}) {
  const [notes, setNotes] = useState<Record<string, string>>({});

  async function reveal(followUpId: string) {
    try {
      const note = unwrap(
        await api.GET('/api/people/{personId}/follow-ups/{followUpId}/private-note', { params: { path: { personId, followUpId } } }),
      );
      setNotes((n) => ({ ...n, [followUpId]: note.privateNote ?? '' }));
    } catch (err) {
      onError(errorText(err));
    }
  }

  return (
    <section className="card">
      <h2>{t.history}</h2>
      {items.length === 0 && <p className="muted small">{t.noHistory}</p>}
      <ul className="plain">
        {items.map((f) => (
          <li key={f.id} className="followup">
            <div className="small muted">
              {formatDate(f.contactedOn)} · {f.authorName}
              {f.engagement ? ` · ${choiceLabel(options?.engagement, f.engagement)}` : ''}
              {f.hasPrivateNote ? ` · 🔒 ${t.restricted}` : ''}
            </div>
            <div>{f.summary}</div>
            {f.hasPrivateNote &&
              canReadRestricted &&
              (notes[f.id] !== undefined ? (
                <div className="restricted small">{notes[f.id]}</div>
              ) : (
                <button className="link small" onClick={() => void reveal(f.id)}>
                  {t.showPrivateNote}
                </button>
              ))}
          </li>
        ))}
      </ul>
    </section>
  );
}
