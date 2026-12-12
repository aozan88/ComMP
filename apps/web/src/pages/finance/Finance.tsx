import {
  manualPaymentMethods,
  obligationStatuses,
  recurrences,
  unwrap,
  type DuesPlan,
  type FinancePurpose,
  type FinanceSummaryRow,
  type Obligation,
  type PaymentTransaction,
  type WebhookDelivery,
} from '@commp/api-client';
import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { api } from '../../api';
import { formatDate, formatDateTime, money, t, todayIso } from '../../i18n';
import { useSession } from '../../session';
import { errorText } from '../people/util';

type Tab = 'summary' | 'obligations' | 'transactions' | 'plans' | 'webhooks';
type Call = () => Promise<{ response: Response; error?: unknown; data?: unknown }>;

/** Staff finance (FIN-01…FIN-07): dues plans, obligations, manual payments, refunds, the webhook log. */
export function Finance() {
  const { can } = useSession();
  const manage = can('Finance.Manage');
  const [tab, setTab] = useState<Tab>('summary');
  const [summary, setSummary] = useState<FinanceSummaryRow[]>([]);
  const [purposes, setPurposes] = useState<FinancePurpose[]>([]);
  const [plans, setPlans] = useState<DuesPlan[]>([]);
  const [obligations, setObligations] = useState<Obligation[]>([]);
  const [transactions, setTransactions] = useState<PaymentTransaction[]>([]);
  const [webhooks, setWebhooks] = useState<WebhookDelivery[]>([]);
  const [statusFilter, setStatusFilter] = useState('');
  const [people, setPeople] = useState<{ id: string; name: string }[]>([]);
  const [paying, setPaying] = useState<Obligation | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [info, setInfo] = useState<string | null>(null);

  const [reloadKey, setReloadKey] = useState(0);
  const reload = useCallback(() => setReloadKey((k) => k + 1), []);

  useEffect(() => {
    let active = true;
    Promise.all([
      api.GET('/api/finance/summary'),
      api.GET('/api/finance/purposes'),
      api.GET('/api/finance/plans'),
      api.GET('/api/finance/obligations', { params: { query: { status: statusFilter || undefined } } }),
      api.GET('/api/finance/transactions'),
      api.GET('/api/finance/webhook-deliveries'),
    ]).then(
      ([s, p, pl, o, tx, wh]) => {
        if (!active) return;
        try {
          setSummary(unwrap(s));
          setPurposes(unwrap(p));
          setPlans(unwrap(pl));
          setObligations(unwrap(o));
          setTransactions(unwrap(tx));
          setWebhooks(unwrap(wh));
          setError(null);
        } catch (err) {
          setError(errorText(err));
        }
      },
      (err: unknown) => active && setError(errorText(err)),
    );
    return () => {
      active = false;
    };
  }, [statusFilter, reloadKey]);

  // A Finance-only role has no People.Read: offer the people it already sees on obligations.
  useEffect(() => {
    if (can('People.Read')) {
      api.GET('/api/people').then(
        (r) => setPeople(unwrap(r).map((p) => ({ id: p.id, name: p.displayName }))),
        () => undefined,
      );
    }
  }, [can]);
  const personOptions = useMemo(() => {
    const map = new Map(people.map((p) => [p.id, p.name]));
    obligations.forEach((o) => map.set(o.personId, map.get(o.personId) ?? o.personName));
    return [...map].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name));
  }, [people, obligations]);

  async function act(call: Call, done?: string) {
    try {
      const data = unwrap(await call()) as { outcome?: string } | undefined;
      setInfo(data?.outcome ? `${t.outcome}: ${data.outcome}` : (done ?? t.saved));
      setError(null);
      reload();
    } catch (err) {
      setError(errorText(err));
    }
  }

  async function exportCsv() {
    try {
      const r = await api.GET('/api/finance/export/obligations.csv', { parseAs: 'blob' });
      const blob = unwrap(r) as Blob;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `obligations-${todayIso()}.csv`;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(errorText(err));
    }
  }

  return (
    <div className="finance">
      <div className="row">
        <h1>{t.finance}</h1>
        <button className="secondary" onClick={() => void exportCsv()}>
          {t.exportCsv}
        </button>
      </div>
      <p className="muted small">{t.financeHint}</p>
      <div className="tabs">
        {(['summary', 'obligations', 'transactions', 'plans', 'webhooks'] as const).map((k) => (
          <button key={k} className={tab === k ? '' : 'secondary'} onClick={() => setTab(k)}>
            {t[k]}
          </button>
        ))}
      </div>
      {error && <p className="error">{error}</p>}
      {info && <p className="ok-text small">{info}</p>}

      {tab === 'summary' && (
        <table className="table">
          <thead>
            <tr>
              <th>{t.purpose}</th>
              <th className="num">{t.expected}</th>
              <th className="num">{t.paid}</th>
              <th className="num">{t.outstanding}</th>
              <th className="num">{t.overdue}</th>
            </tr>
          </thead>
          <tbody>
            {summary.map((r) => (
              <tr key={`${r.purposeName}-${r.currency}`}>
                <td>
                  {r.purposeName} <span className="badge">{t.categoryLabel[r.category] ?? r.category}</span>
                </td>
                <td className="num">{money(r.expected, r.currency)}</td>
                <td className="num">{money(r.paid, r.currency)}</td>
                <td className="num">{money(r.outstanding, r.currency)}</td>
                <td className={`num${Number(r.overdueCount) > 0 ? ' due' : ''}`}>{r.overdueCount}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {tab === 'obligations' && (
        <>
          <div className="row start filters">
            <label>
              {t.status}
              <select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
                <option value="">{t.all}</option>
                {obligationStatuses.map((s) => (
                  <option key={s} value={s}>
                    {t.obligationStatus[s]}
                  </option>
                ))}
              </select>
            </label>
          </div>
          {manage && <NewObligation purposes={purposes} plans={plans} people={personOptions} onSubmit={act} />}
          {paying && <ManualPayment obligation={paying} onCancel={() => setPaying(null)} onSubmit={(c) => act(c).then(() => setPaying(null))} />}
          <table className="table">
            <thead>
              <tr>
                <th>{t.person}</th>
                <th>{t.purpose}</th>
                <th>{t.dueOn}</th>
                <th className="num">{t.amount}</th>
                <th className="num">{t.outstanding}</th>
                <th>{t.status}</th>
                {manage && <th />}
              </tr>
            </thead>
            <tbody>
              {obligations.map((o) => {
                const open = ['Expected', 'PartiallyPaid', 'Overdue'].includes(o.status);
                return (
                  <tr key={o.id}>
                    <td>{o.personName}</td>
                    <td>
                      {o.purposeName}
                      <div className="muted small">{o.description}</div>
                    </td>
                    <td>{formatDate(o.dueOn)}</td>
                    <td className="num">{money(o.amount, o.currency)}</td>
                    <td className="num">{money(o.outstanding, o.currency)}</td>
                    <td className={o.status === 'Overdue' ? 'due' : undefined}>{t.obligationStatus[o.status] ?? o.status}</td>
                    {manage && (
                      <td className="actions">
                        {open && <button onClick={() => setPaying(o)}>{t.recordPayment}</button>}
                        {open && Number(o.paidAmount) === 0 && (
                          <button
                            className="secondary"
                            onClick={() =>
                              void act(() => api.POST('/api/finance/obligations/{obligationId}/exempt', { params: { path: { obligationId: o.id } } }))
                            }
                          >
                            {t.exempt}
                          </button>
                        )}
                      </td>
                    )}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </>
      )}

      {tab === 'transactions' && (
        <table className="table">
          <thead>
            <tr>
              <th>{t.when}</th>
              <th>{t.person}</th>
              <th>{t.method}</th>
              <th className="num">{t.amount}</th>
              <th>{t.reference}</th>
              {manage && <th />}
            </tr>
          </thead>
          <tbody>
            {transactions.map((x) => (
              <tr key={x.id}>
                <td>{formatDateTime(x.occurredAtUtc)}</td>
                <td>{x.personName}</td>
                <td>
                  <span className="badge">{t.kindLabel[x.kind] ?? x.kind}</span> {t.methodLabel[x.method] ?? x.method}
                </td>
                <td className="num">{money(x.kind === 'Refund' ? -Number(x.amount) : x.amount, x.currency)}</td>
                <td className="small">{x.providerTransactionId ?? x.externalReference ?? '—'}</td>
                {manage && (
                  <td>
                    {x.kind === 'Payment' && <RefundButton tx={x} onSubmit={act} />}
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {tab === 'plans' && (
        <>
          {manage && <NewPlan purposes={purposes} onSubmit={act} />}
          <table className="table">
            <thead>
              <tr>
                <th>{t.plan}</th>
                <th>{t.purpose}</th>
                <th className="num">{t.amount}</th>
                <th>{t.recurrence}</th>
                <th>{t.effectiveFrom}</th>
              </tr>
            </thead>
            <tbody>
              {plans.map((p) => (
                <tr key={p.id}>
                  <td>{p.name}</td>
                  <td>{p.purposeName}</td>
                  <td className="num">{money(p.amount, p.currency)}</td>
                  <td>{t.recurrenceLabel[p.recurrence] ?? p.recurrence}</td>
                  <td>{formatDate(p.effectiveFrom)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <h3>{t.legalRecipient}</h3>
          <ul className="plain small">
            {purposes.map((p) => (
              <li key={p.id}>
                <strong>{p.name}</strong> ({t.categoryLabel[p.category] ?? p.category}
                {p.subOrganizationName ? ` · ${p.subOrganizationName}` : ''}) → {p.account.legalRecipient} · {p.account.name} ({p.account.currency})
              </li>
            ))}
          </ul>
        </>
      )}

      {tab === 'webhooks' && (
        <>
          <p className="demo-banner">{t.demoOnly}</p>
          <table className="table">
            <thead>
              <tr>
                <th>{t.received}</th>
                <th>{t.eventId}</th>
                <th>{t.outcome}</th>
                <th className="num">{t.duplicates}</th>
                {manage && <th />}
              </tr>
            </thead>
            <tbody>
              {webhooks.map((w) => (
                <tr key={w.id}>
                  <td>{formatDateTime(w.receivedAtUtc)}</td>
                  <td className="small">
                    {w.eventType ?? '—'}
                    <div className="muted">{w.eventId}</div>
                  </td>
                  <td>
                    <code>{w.outcome}</code>
                  </td>
                  <td className="num">{w.duplicateCount}</td>
                  {manage && (
                    <td>
                      <button
                        className="secondary"
                        onClick={() =>
                          void act(() =>
                            api.POST('/api/finance/simulator/webhook-deliveries/{deliveryId}/replay', { params: { path: { deliveryId: w.id } } }),
                          )
                        }
                      >
                        {t.replay}
                      </button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </div>
  );
}

function NewObligation({
  purposes,
  plans,
  people,
  onSubmit,
}: {
  purposes: FinancePurpose[];
  plans: DuesPlan[];
  people: { id: string; name: string }[];
  onSubmit: (call: Call) => Promise<void>;
}) {
  const [open, setOpen] = useState(false);
  const [purposeId, setPurposeId] = useState('');
  const purposePlans = plans.filter((p) => p.purposeId === purposeId);
  const currency = purposes.find((p) => p.id === purposeId)?.account.currency ?? '';

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const planId = (f.get('planId') as string) || null;
    const amount = f.get('amount') as string;
    await onSubmit(() =>
      api.POST('/api/finance/obligations', {
        body: {
          personId: f.get('personId') as string,
          purposeId,
          duesPlanId: planId,
          description: (f.get('description') as string) || null,
          amount: planId ? null : amount,
          currency: planId ? null : currency,
          dueOn: f.get('dueOn') as string,
        },
      }),
    );
    setOpen(false);
  }

  if (!open) {
    return (
      <p>
        <button onClick={() => setOpen(true)}>{t.newObligation}</button>
      </p>
    );
  }
  return (
    <form className="card stack" onSubmit={(e) => void submit(e)}>
      <h2>{t.newObligation}</h2>
      <div className="grid2">
        <label>
          {t.person}
          <select name="personId" required>
            <option value="" />
            {people.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.purpose}
          <select value={purposeId} onChange={(e) => setPurposeId(e.target.value)} required>
            <option value="" />
            {purposes.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.plan}
          <select name="planId">
            <option value="">{t.noPlan}</option>
            {purposePlans.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name} · {money(p.amount, p.currency)}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.amount} {currency && `(${currency})`}
          <input name="amount" type="number" min="0.01" step="0.01" />
        </label>
        <label>
          {t.dueOn}
          <input name="dueOn" type="date" defaultValue={todayIso()} required />
        </label>
        <label>
          {t.description}
          <input name="description" />
        </label>
      </div>
      <div className="row start">
        <button type="submit">{t.create}</button>
        <button type="button" className="secondary" onClick={() => setOpen(false)}>
          {t.cancel}
        </button>
      </div>
    </form>
  );
}

function ManualPayment({ obligation, onSubmit, onCancel }: { obligation: Obligation; onSubmit: (call: Call) => Promise<void>; onCancel: () => void }) {
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    await onSubmit(() =>
      api.POST('/api/finance/payments/manual', {
        body: {
          obligationId: obligation.id,
          method: f.get('method') as string,
          amount: f.get('amount') as string,
          currency: obligation.currency,
          receivedOn: f.get('receivedOn') as string,
          externalReference: (f.get('reference') as string) || null,
        },
      }),
    );
  }
  return (
    <form className="card stack" onSubmit={(e) => void submit(e)}>
      <h2>
        {t.recordPayment}: {obligation.personName} · {obligation.purposeName}
      </h2>
      <div className="grid2">
        <label>
          {t.method}
          <select name="method">
            {manualPaymentMethods.map((m) => (
              <option key={m} value={m}>
                {t.methodLabel[m]}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.amount} ({obligation.currency})
          <input name="amount" type="number" min="0.01" step="0.01" max={Number(obligation.outstanding)} defaultValue={Number(obligation.outstanding)} required />
        </label>
        <label>
          {t.receivedOn}
          <input name="receivedOn" type="date" defaultValue={todayIso()} required />
        </label>
        <label>
          {t.reference}
          <input name="reference" />
        </label>
      </div>
      <div className="row start">
        <button type="submit">{t.save}</button>
        <button type="button" className="secondary" onClick={onCancel}>
          {t.cancel}
        </button>
      </div>
    </form>
  );
}

function RefundButton({ tx, onSubmit }: { tx: PaymentTransaction; onSubmit: (call: Call) => Promise<void> }) {
  const [amount, setAmount] = useState('');
  const online = tx.method === 'Online';
  if (online && !tx.attemptId) return null;
  return (
    <form
      className="row start"
      onSubmit={(e) => {
        e.preventDefault();
        void onSubmit(() =>
          online
            ? api.POST('/api/finance/simulator/attempts/{attemptId}/refund', { params: { path: { attemptId: tx.attemptId! } }, body: { amount } })
            : api.POST('/api/finance/transactions/{transactionId}/refund', { params: { path: { transactionId: tx.id } }, body: { amount } }),
        ).then(() => setAmount(''));
      }}
    >
      <input type="number" min="0.01" step="0.01" max={Number(tx.amount)} value={amount} onChange={(e) => setAmount(e.target.value)} required style={{ width: '6rem' }} />
      <button className="secondary" type="submit">
        {online ? t.refundViaProvider : t.refund}
      </button>
    </form>
  );
}

function NewPlan({ purposes, onSubmit }: { purposes: FinancePurpose[]; onSubmit: (call: Call) => Promise<void> }) {
  const [open, setOpen] = useState(false);
  const [purposeId, setPurposeId] = useState('');
  const currency = purposes.find((p) => p.id === purposeId)?.account.currency ?? '';

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    await onSubmit(() =>
      api.POST('/api/finance/plans', {
        body: {
          purposeId,
          name: f.get('name') as string,
          amount: f.get('amount') as string,
          currency,
          recurrence: f.get('recurrence') as string,
          effectiveFrom: f.get('effectiveFrom') as string,
          effectiveTo: null,
          courseId: null,
        },
      }),
    );
    setOpen(false);
  }

  if (!open) {
    return (
      <p>
        <button onClick={() => setOpen(true)}>{t.newPlan}</button>
      </p>
    );
  }
  return (
    <form className="card stack" onSubmit={(e) => void submit(e)}>
      <h2>{t.newPlan}</h2>
      <div className="grid2">
        <label>
          {t.purpose}
          <select value={purposeId} onChange={(e) => setPurposeId(e.target.value)} required>
            <option value="" />
            {purposes.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.plan}
          <input name="name" required />
        </label>
        <label>
          {t.amount} {currency && `(${currency})`}
          <input name="amount" type="number" min="0.01" step="0.01" required />
        </label>
        <label>
          {t.recurrence}
          <select name="recurrence">
            {recurrences.map((r) => (
              <option key={r} value={r}>
                {t.recurrenceLabel[r]}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.effectiveFrom}
          <input name="effectiveFrom" type="date" defaultValue={todayIso()} required />
        </label>
      </div>
      <div className="row start">
        <button type="submit">{t.create}</button>
        <button type="button" className="secondary" onClick={() => setOpen(false)}>
          {t.cancel}
        </button>
      </div>
    </form>
  );
}
