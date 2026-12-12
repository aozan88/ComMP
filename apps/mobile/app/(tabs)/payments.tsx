import { ApiError, formatMoney, unwrap, type Obligation } from '@commp/api-client';
import { router, useFocusEffect } from 'expo-router';
import * as WebBrowser from 'expo-web-browser';
import { useCallback, useState } from 'react';
import { Text, View } from 'react-native';
import { useAuth } from '../../src/auth/AuthProvider';
import { api } from '../../src/client';
import { formatDate } from '../../src/events/logic';
import { translateOptional } from '../../src/i18n';
import { canPay, pollAttempt, reachableCheckoutUrl, sortObligations, toAmount } from '../../src/payments/logic';
import { apiUrl, locale, t, theme } from '../../src/product';
import { useLoad } from '../../src/useLoad';
import { Badge, Button, Card, ErrorText, Loading, LoadError, Muted, Screen } from '../../src/ui';

type Flow = { obligationId: string; message: string; tone: 'info' | 'success' | 'danger'; demo?: boolean } | null;

const statusColor = (status: string) =>
  status === 'Paid' ? theme.colors.success : status === 'Overdue' ? theme.colors.danger : status === 'Exempt' ? theme.colors.muted : theme.colors.accent;

export default function Payments() {
  const { status } = useAuth();
  if (status === 'restoring') {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (status === 'signedOut') {
    return (
      <Screen>
        <Card>
          <Muted>{t('auth.signInPrompt')}</Muted>
          <Button label={t('auth.title')} onPress={() => router.push('/sign-in')} />
        </Card>
      </Screen>
    );
  }
  return <MyObligations />;
}

function MyObligations() {
  const obligations = useLoad((signal) => api.GET('/api/me/obligations', { signal }).then(unwrap));
  const [busy, setBusy] = useState<string | null>(null);
  const [flow, setFlow] = useState<Flow>(null);

  const { reload } = obligations;
  useFocusEffect(useCallback(() => reload(), [reload]));

  const pay = async (o: Obligation) => {
    setBusy(o.id);
    setFlow(null);
    try {
      const checkout = unwrap(await api.POST('/api/me/obligations/{obligationId}/checkout', { params: { path: { obligationId: o.id } } }));
      setFlow({ obligationId: o.id, message: t('pay.waiting'), tone: 'info', demo: checkout.isDemo });
      const url = __DEV__ ? reachableCheckoutUrl(checkout.checkoutUrl, apiUrl) : checkout.checkoutUrl;
      // The hosted page (DEMO ONLY for the simulator) opens in an in-app browser tab.
      // A redirect back never confirms a payment; only the webhook does, so we poll.
      await WebBrowser.openBrowserAsync(url, { toolbarColor: theme.colors.primary, showTitle: true });
      const result = await pollAttempt(() =>
        api.GET('/api/me/payment-attempts/{attemptId}', { params: { path: { attemptId: checkout.attemptId } } }).then(unwrap),
      );
      const s = result.attempt?.status;
      setFlow({
        obligationId: o.id,
        message:
          result.kind === 'pending' ? t('pay.pending') : s === 'Succeeded' ? t('pay.succeeded') : s === 'Cancelled' ? t('pay.cancelled') : t('pay.failed'),
        tone: result.kind === 'settled' && s === 'Succeeded' ? 'success' : result.kind === 'pending' ? 'info' : 'danger',
        demo: checkout.isDemo,
      });
      reload();
    } catch (error) {
      const message = error instanceof ApiError && error.status === 409 ? t('pay.alreadyOpen') : error instanceof ApiError ? t('common.error') : t('common.offline');
      setFlow({ obligationId: o.id, message, tone: 'danger' });
    } finally {
      setBusy(null);
    }
  };

  if (obligations.state.kind === 'loading') {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (obligations.state.kind === 'error') {
    return (
      <Screen>
        <LoadError onRetry={reload} />
      </Screen>
    );
  }

  const items = sortObligations(obligations.state.data);
  return (
    <Screen refreshing={false} onRefresh={reload}>
      {items.length === 0 && <Muted>{t('pay.empty')}</Muted>}
      {items.map((o) => (
        <Card key={o.id} accent={statusColor(o.status)}>
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'flex-start', gap: 8 }}>
            <View style={{ flex: 1, gap: 2 }}>
              <Text style={{ fontSize: 17, fontWeight: '700', color: theme.colors.text }}>{o.purposeName}</Text>
              <Muted>{o.description}</Muted>
            </View>
            <Badge tone={o.status === 'Paid' ? 'primary' : 'accent'} label={translateOptional(locale, `ob.${o.status}`, o.status)} />
          </View>
          <Text style={{ fontSize: 20, fontWeight: '700', color: theme.colors.text }}>{formatMoney(o.amount, o.currency, locale)}</Text>
          {toAmount(o.paidAmount) > 0 && toAmount(o.outstanding) > 0 && (
            <Muted>
              {t('pay.paid')}: {formatMoney(o.paidAmount, o.currency, locale)} · {t('pay.outstanding')}: {formatMoney(o.outstanding, o.currency, locale)}
            </Muted>
          )}
          <Muted>
            {t('pay.due')}: {formatDate(o.dueOn, locale)} · {t('pay.recipient')}: {o.legalRecipient}
          </Muted>
          {flow?.obligationId === o.id && flow.demo && <DemoBanner />}
          {canPay(o) && (
            <>
              <Button
                label={`${t('pay.payNow')} · ${formatMoney(o.outstanding, o.currency, locale)}`}
                busy={busy === o.id}
                disabled={busy !== null && busy !== o.id}
                onPress={() => void pay(o)}
              />
            </>
          )}
          {flow?.obligationId === o.id &&
            (flow.tone === 'danger' ? (
              <ErrorText>{flow.message}</ErrorText>
            ) : (
              <Text style={{ color: flow.tone === 'success' ? theme.colors.success : theme.colors.text, fontWeight: '600' }}>{flow.message}</Text>
            ))}
        </Card>
      ))}
      <Muted>{t('pay.onlyWebhook')}</Muted>
    </Screen>
  );
}

/** D-09: the simulator is always labelled DEMO ONLY. */
function DemoBanner() {
  return (
    <View accessibilityRole="text" style={{ backgroundColor: theme.colors.danger, borderRadius: theme.radius, padding: 8 }}>
      <Text style={{ color: theme.colors.onPrimary, fontWeight: '700', textAlign: 'center' }}>{t('pay.demo')}</Text>
    </View>
  );
}
