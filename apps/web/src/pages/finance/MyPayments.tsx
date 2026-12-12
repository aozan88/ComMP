import { unwrap, type Obligation, type PaymentAttempt } from '@commp/api-client';
import { useEffect, useRef, useState } from 'react';
import { api } from '../../api';
import { formatDate, money, t } from '../../i18n';
import { errorText } from '../people/util';

const payable = new Set(['Expected', 'PartiallyPaid', 'Overdue']);

/** The signed-in person's obligations and online checkout (FIN-05). Paid only after the provider webhook. */
export function MyPayments() {
  const [items, setItems] = useState<Obligation[] | null>(null);
  const [attempt, setAttempt] = useState<PaymentAttempt | null>(null);
  const [isDemo, setIsDemo] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const timer = useRef<number | null>(null);

  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    api.GET('/api/me/obligations').then(
      (r) => setItems(unwrap(r)),
      (err: unknown) => setError(errorText(err)),
    );
  }, [reloadKey]);

  useEffect(
    () => () => {
      if (timer.current) window.clearInterval(timer.current);
    },
    [],
  );

  async function pay(o: Obligation) {
    setError(null);
    // Open the tab synchronously so pop-up blockers allow it; point it at the checkout once known.
    const tab = window.open('', '_blank');
    try {
      const checkout = unwrap(await api.POST('/api/me/obligations/{obligationId}/checkout', { params: { path: { obligationId: o.id } } }));
      setIsDemo(checkout.isDemo);
      if (tab) tab.location.assign(checkout.checkoutUrl);
      else window.location.assign(checkout.checkoutUrl);
      setAttempt(unwrap(await api.GET('/api/me/payment-attempts/{attemptId}', { params: { path: { attemptId: checkout.attemptId } } })));
      if (timer.current) window.clearInterval(timer.current);
      timer.current = window.setInterval(() => {
        void (async () => {
          const a = unwrap(await api.GET('/api/me/payment-attempts/{attemptId}', { params: { path: { attemptId: checkout.attemptId } } }));
          setAttempt(a);
          if (a.status !== 'Created' && timer.current) {
            window.clearInterval(timer.current);
            timer.current = null;
            setReloadKey((k) => k + 1);
          }
        })().catch(() => undefined);
      }, 2000);
    } catch (err) {
      tab?.close();
      setError(errorText(err));
    }
  }

  return (
    <section className="card">
      <h2>{t.myPayments}</h2>
      {error && <p className="error">{error}</p>}
      {attempt && (
        <div className="notice">
          {isDemo && <p className="demo-banner">{t.demoOnly}</p>}
          <p className="small">
            {attempt.status === 'Created' ? t.checkoutOpened : null} {t.status}: <strong>{t.attemptStatus[attempt.status] ?? attempt.status}</strong>
            {attempt.status === 'Created' && <span className="muted"> · {t.waitingForProvider}</span>}
          </p>
        </div>
      )}
      {items === null ? (
        <p className="muted">{t.loading}</p>
      ) : items.length === 0 ? (
        <p className="muted">{t.noObligations}</p>
      ) : (
        <table className="table">
          <thead>
            <tr>
              <th>{t.purpose}</th>
              <th>{t.dueOn}</th>
              <th>{t.amount}</th>
              <th>{t.outstanding}</th>
              <th>{t.status}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {items.map((o) => (
              <tr key={o.id}>
                <td>
                  {o.purposeName}
                  <div className="muted small">
                    {o.description} · {t.legalRecipient}: {o.legalRecipient}
                  </div>
                </td>
                <td>{formatDate(o.dueOn)}</td>
                <td>{money(o.amount, o.currency)}</td>
                <td>{money(o.outstanding, o.currency)}</td>
                <td className={o.status === 'Overdue' ? 'due' : undefined}>{t.obligationStatus[o.status] ?? o.status}</td>
                <td>
                  {payable.has(o.status) && (
                    <button onClick={() => void pay(o)} disabled={attempt?.status === 'Created'}>
                      {t.payOnline}
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  );
}
