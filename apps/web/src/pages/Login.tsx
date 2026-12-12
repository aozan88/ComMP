import { ApiError } from '@commp/api-client';
import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router';
import { requestCode } from '../api';
import { t } from '../i18n';
import { useSession } from '../session';
import { useSystemStatus } from '../useSystemStatus';

export function Login() {
  const { me, signIn } = useSession();
  const navigate = useNavigate();
  const location = useLocation();
  const [contact, setContact] = useState('');
  const [code, setCode] = useState('');
  const [step, setStep] = useState<'contact' | 'code'>('contact');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const status = useSystemStatus();
  const isDemo = status.kind === 'ok' && status.status.environment === 'Demo';
  const next = (location.state as { from?: string } | null)?.from ?? '/admin';

  if (me) {
    return <Navigate to={next} replace />;
  }

  async function onSend(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await requestCode(contact);
      setStep('code');
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setBusy(false);
    }
  }

  async function onVerify(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await signIn(contact, code);
      navigate(next, { replace: true });
    } catch (err) {
      setError(err instanceof ApiError && err.status === 401 ? t.wrongCode : String(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card narrow">
      <h1>{t.signIn}</h1>
      {step === 'contact' ? (
        <form onSubmit={onSend} className="stack">
          <label>
            {t.contactLabel}
            <input value={contact} onChange={(e) => setContact(e.target.value)} autoComplete="username" required autoFocus />
          </label>
          <button disabled={busy}>{t.sendCode}</button>
        </form>
      ) : (
        <form onSubmit={onVerify} className="stack">
          <p className="muted">{t.codeSent}</p>
          <label>
            {t.codeLabel}
            <input
              value={code}
              onChange={(e) => setCode(e.target.value)}
              inputMode="numeric"
              autoComplete="one-time-code"
              pattern="[0-9]{6}"
              required
              autoFocus
            />
          </label>
          <button disabled={busy}>{t.verify}</button>
          {import.meta.env.DEV && <p className="muted small">{t.devHint}</p>}
          {isDemo && (
            <p className="muted small">
              {t.demoHint}{' '}
              <Link to="/demo/inbox" target="_blank">
                {t.demoInbox}
              </Link>
            </p>
          )}
        </form>
      )}
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
    </section>
  );
}
