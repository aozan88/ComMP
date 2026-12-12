/**
 * Member payment rules for the app (slice E). The app never decides that something
 * is paid: only the provider's verified webhook does (D-09), and the app polls for it.
 */
import type { Obligation, PaymentAttempt } from '@commp/api-client';

const PAYABLE = new Set(['Expected', 'PartiallyPaid', 'Overdue']);

/** decimal comes as number | string in OpenAPI. */
export function toAmount(value: number | string): number {
  const n = typeof value === 'number' ? value : Number.parseFloat(value);
  return Number.isFinite(n) ? n : 0;
}

export function canPay(o: Obligation): boolean {
  return PAYABLE.has(o.status) && toAmount(o.outstanding) > 0;
}

/** Overdue first, then by due date; settled items last. */
export function sortObligations(items: readonly Obligation[]): Obligation[] {
  const rank = (o: Obligation) => (o.status === 'Overdue' ? 0 : canPay(o) ? 1 : 2);
  return [...items].sort((a, b) => rank(a) - rank(b) || a.dueOn.localeCompare(b.dueOn));
}

/**
 * Development only: the API builds checkout links from its configured public URL,
 * which is localhost on a developer PC. A phone or emulator reaches the API at another
 * address, so a loopback checkout link is moved onto the app's API origin.
 */
export function reachableCheckoutUrl(checkoutUrl: string, apiUrl: string): string {
  const target = new URL(checkoutUrl);
  if (!['localhost', '127.0.0.1', '[::1]'].includes(target.hostname)) return checkoutUrl;
  const api = new URL(apiUrl);
  target.protocol = api.protocol;
  target.host = api.host;
  return target.toString();
}

export type PollResult = { kind: 'settled'; attempt: PaymentAttempt } | { kind: 'pending'; attempt: PaymentAttempt | null };

/** Polls until the webhook has moved the attempt out of Created, or the time is up. */
export async function pollAttempt(
  load: () => Promise<PaymentAttempt>,
  options: { intervalMs?: number; timeoutMs?: number; signal?: AbortSignal; sleep?: (ms: number) => Promise<void> } = {},
): Promise<PollResult> {
  const { intervalMs = 2000, timeoutMs = 60_000, signal } = options;
  const sleep = options.sleep ?? ((ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms)));
  let last: PaymentAttempt | null = null;
  for (let waited = 0; waited <= timeoutMs && !signal?.aborted; waited += intervalMs) {
    last = await load();
    if (last.status !== 'Created') return { kind: 'settled', attempt: last };
    await sleep(intervalMs);
  }
  return { kind: 'pending', attempt: last };
}
