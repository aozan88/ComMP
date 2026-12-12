import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router';
import { apiUrl } from '../env';
import { formatDateTime, t } from '../i18n';

type Entry = { contact: string; code: string; sentAt: string; expiresAt: string };
type State = { kind: 'idle' } | { kind: 'ok'; codes: Entry[] } | { kind: 'error' };

const storageKey = 'commp-demo-inbox-key';

async function loadInbox(key: string): Promise<Entry[]> {
  const response = await fetch(`${apiUrl}/api/demo/inbox`, { headers: { 'X-Demo-Key': key }, credentials: 'omit' });
  if (!response.ok) {
    throw new Error(String(response.status));
  }
  return ((await response.json()) as { codes: Entry[] }).codes;
}

/**
 * Hosted demo only (D-36): shows the latest sign-in codes to testers who hold the demo key.
 * The key is typed in, kept for this browser tab only and never built into any bundle.
 */
export function DemoInbox() {
  const [key, setKey] = useState(() => sessionStorage.getItem(storageKey) ?? '');
  const [activeKey, setActiveKey] = useState(key);
  const [state, setState] = useState<State>({ kind: 'idle' });
  const [tick, setTick] = useState(0);

  useEffect(() => {
    if (!activeKey) {
      return;
    }
    let cancelled = false;
    loadInbox(activeKey).then(
      (codes) => !cancelled && setState({ kind: 'ok', codes }),
      () => !cancelled && setState({ kind: 'error' }),
    );
    const timer = setTimeout(() => setTick((n) => n + 1), 5000);
    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [activeKey, tick]);

  function onSubmit(e: FormEvent) {
    e.preventDefault();
    sessionStorage.setItem(storageKey, key);
    setActiveKey(key);
    setTick((n) => n + 1);
  }

  return (
    <section className="card">
      <h1>{t.demoInbox}</h1>
      <p className="muted">{t.demoInboxIntro}</p>
      <form onSubmit={onSubmit} className="row start demo-key">
        <label>
          {t.demoKey}
          <input type="password" value={key} onChange={(e) => setKey(e.target.value)} autoComplete="off" required />
        </label>
        <button>{t.show}</button>
      </form>
      {state.kind === 'error' && (
        <p className="error" role="alert">
          {t.demoKeyWrong}
        </p>
      )}
      {state.kind === 'ok' &&
        (state.codes.length === 0 ? (
          <p className="muted">{t.noCodes}</p>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>{t.contact}</th>
                <th>{t.code}</th>
                <th>{t.sentAt}</th>
              </tr>
            </thead>
            <tbody>
              {state.codes.map((c) => (
                <tr key={c.contact}>
                  <td>{c.contact}</td>
                  <td>
                    <strong className="otp-code">{c.code}</strong>
                  </td>
                  <td>{formatDateTime(c.sentAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ))}
      <p>
        <Link to="/login">{t.signIn}</Link>
      </p>
    </section>
  );
}
