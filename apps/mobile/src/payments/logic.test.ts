import type { Obligation, PaymentAttempt } from '@commp/api-client';
import { describe, expect, it, vi } from 'vitest';
import { canPay, pollAttempt, reachableCheckoutUrl, sortObligations, toAmount } from './logic';

const ob = (patch: Partial<Obligation>): Obligation => ({
  id: 'o',
  personId: 'p',
  personName: 'Ayşe Demo',
  purposeId: 'u',
  purposeName: 'Aidat',
  category: 'Dues',
  description: 'Aralık aidatı',
  amount: 250,
  paidAmount: 0,
  outstanding: 250,
  currency: 'TRY',
  dueOn: '2026-12-15',
  status: 'Expected',
  legalRecipient: 'Dernek',
  ...patch,
});

const attempt = (status: string): PaymentAttempt => ({
  id: 'a',
  obligationId: 'o',
  status,
  amount: 250,
  currency: 'TRY',
  provider: 'Simulated',
  isDemo: true,
  createdAtUtc: '2026-12-12T10:00:00Z',
  completedAtUtc: null,
  obligationStatus: 'Expected',
});

describe('payments logic', () => {
  it('offers payment only for open amounts', () => {
    expect(canPay(ob({}))).toBe(true);
    expect(canPay(ob({ status: 'Overdue' }))).toBe(true);
    expect(canPay(ob({ status: 'PartiallyPaid', outstanding: '100.50' }))).toBe(true);
    expect(canPay(ob({ status: 'Paid', outstanding: 0 }))).toBe(false);
    expect(canPay(ob({ status: 'Exempt' }))).toBe(false);
    expect(canPay(ob({ status: 'Refunded' }))).toBe(false);
  });

  it('parses decimals sent as strings', () => {
    expect(toAmount('100.50')).toBe(100.5);
    expect(toAmount(7)).toBe(7);
  });

  it('lists overdue first, then open by due date, then settled', () => {
    const items = [
      ob({ id: 'paid', status: 'Paid', outstanding: 0, dueOn: '2026-11-01' }),
      ob({ id: 'later', dueOn: '2027-01-15' }),
      ob({ id: 'overdue', status: 'Overdue', dueOn: '2026-12-01' }),
      ob({ id: 'soon', dueOn: '2026-12-15' }),
    ];
    expect(sortObligations(items).map((o) => o.id)).toEqual(['overdue', 'soon', 'later', 'paid']);
  });

  it('moves a loopback checkout link onto the API origin the phone uses', () => {
    expect(reachableCheckoutUrl('http://localhost:5080/api/payments/simulator/checkout/a1', 'http://192.168.1.20:5080')).toBe(
      'http://192.168.1.20:5080/api/payments/simulator/checkout/a1',
    );
    expect(reachableCheckoutUrl('https://pay.example.test/c/1', 'http://10.0.2.2:5080')).toBe('https://pay.example.test/c/1');
  });

  it('polls until the webhook settles the attempt', async () => {
    const load = vi.fn().mockResolvedValueOnce(attempt('Created')).mockResolvedValueOnce(attempt('Created')).mockResolvedValue(attempt('Succeeded'));
    const result = await pollAttempt(load, { sleep: async () => undefined });
    expect(result.kind).toBe('settled');
    expect(result.attempt?.status).toBe('Succeeded');
    expect(load).toHaveBeenCalledTimes(3);
  });

  it('gives up after the timeout and reports pending', async () => {
    const load = vi.fn().mockResolvedValue(attempt('Created'));
    const result = await pollAttempt(load, { intervalMs: 10, timeoutMs: 30, sleep: async () => undefined });
    expect(result.kind).toBe('pending');
    expect(load).toHaveBeenCalledTimes(4);
  });
});
