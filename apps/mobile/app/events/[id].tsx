import { ApiError, unwrap, type EventSummary } from '@commp/api-client';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Pressable, Switch, Text, View } from 'react-native';
import { useAuth } from '../../src/auth/AuthProvider';
import { api } from '../../src/client';
import { eventAction, formatRange, toInt } from '../../src/events/logic';
import { translateOptional } from '../../src/i18n';
import { locale, t, theme, timeZone } from '../../src/product';
import { useLoad } from '../../src/useLoad';
import { Badge, Button, Card, ErrorText, Field, Loading, LoadError, Muted, Screen, Title } from '../../src/ui';

function errorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 403) return t('events.membersOnly');
    if (error.status === 409) return error.problem?.title ?? t('events.alreadyRegistered');
    return t('common.error');
  }
  return t('common.offline');
}

export default function EventDetail() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { status } = useAuth();
  const event = useLoad(
    (signal) => api.GET('/api/events/{eventId}', { params: { path: { eventId: id } }, signal }).then(unwrap),
    `${id}:${status}`,
  );

  if (event.state.kind === 'loading') {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (event.state.kind === 'error') {
    return (
      <Screen>
        <LoadError onRetry={event.reload} />
      </Screen>
    );
  }

  const e = event.state.data;
  return (
    <Screen refreshing={false} onRefresh={event.reload}>
      <Stack.Screen options={{ title: e.title }} />
      <Title>{e.title}</Title>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
        {e.subOrganizationName && <Badge tone="muted" label={e.subOrganizationName} />}
        <Badge tone="muted" label={translateOptional(locale, `visibility.${e.visibility}`, e.visibility)} />
        {e.myRegistrationStatus && e.myRegistrationStatus !== 'Cancelled' && (
          <Badge tone="accent" label={translateOptional(locale, `reg.${e.myRegistrationStatus}`, e.myRegistrationStatus)} />
        )}
      </View>

      <Card>
        <Muted>{t('events.when')}</Muted>
        <Text style={{ fontSize: 16, color: theme.colors.text }}>
          {formatRange(e.startsAtUtc, e.endsAtUtc, locale, timeZone)}
        </Text>
        {(e.location || e.branchName) && (
          <>
            <Muted>{t('events.where')}</Muted>
            <Text style={{ fontSize: 16, color: theme.colors.text }}>{[...new Set([e.location, e.branchName].filter(Boolean))].join(' · ')}</Text>
          </>
        )}
        {toInt(e.seatsLeft) !== null && (
          <Muted>{toInt(e.seatsLeft) === 0 ? t('events.full') : `${t('events.seatsLeft')}: ${toInt(e.seatsLeft)}`}</Muted>
        )}
      </Card>

      {e.description && (
        <Card>
          <Text style={{ fontSize: 16, lineHeight: 22, color: theme.colors.text }}>{e.description}</Text>
        </Card>
      )}

      <Actions event={e} signedIn={status === 'signedIn'} onChanged={event.setData} onSettled={event.reload} />
    </Screen>
  );
}

function Actions({
  event,
  signedIn,
  onChanged,
  onSettled,
}: {
  event: EventSummary;
  signedIn: boolean;
  onChanged: (e: EventSummary) => void;
  /** Reloads the event so seats and status come from the server. */
  onSettled: () => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const action = eventAction(event, signedIn);
  const path = { params: { path: { eventId: event.id } } };

  const run = async (fn: () => Promise<string | null>) => {
    setBusy(true);
    setError(null);
    try {
      onChanged({ ...event, myRegistrationStatus: await fn() });
      onSettled();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  };
  const register = () => run(async () => unwrap(await api.POST('/api/events/{eventId}/registrations', path)).status);
  const cancel = () =>
    run(async () => {
      unwrap(await api.DELETE('/api/events/{eventId}/registrations/me', path));
      return 'Cancelled';
    });

  let body;
  switch (action.kind) {
    case 'join':
      body = <Button label={action.waitlist ? t('events.joinWaitlist') : t('events.join')} busy={busy} onPress={() => void register()} />;
      break;
    case 'request':
      body = <Button label={t('events.request')} busy={busy} onPress={() => void register()} />;
      break;
    case 'accept':
      body = (
        <>
          <Button label={t('events.accept')} busy={busy} onPress={() => void register()} />
          <Button label={t('events.declineInvite')} variant="secondary" disabled={busy} onPress={() => void cancel()} />
        </>
      );
      break;
    case 'cancel':
      body = <Button label={t('events.cancel')} variant="secondary" busy={busy} onPress={() => void cancel()} />;
      break;
    case 'signIn':
      body = <Button label={t('events.signInToJoin')} onPress={() => router.push('/sign-in')} />;
      break;
    case 'guestRequest':
      body = <GuestRequest eventId={event.id} />;
      break;
    case 'none':
      body = <Muted>{t(`events.reason.${action.reason}`)}</Muted>;
      break;
  }

  return (
    <View style={{ gap: 10 }}>
      {body}
      {error && <ErrorText>{error}</ErrorText>}
    </View>
  );
}

/** EVT: a guest without an account asks to join a public event (no account is created). */
function GuestRequest({ eventId }: { eventId: string }) {
  const [givenName, setGivenName] = useState('');
  const [familyName, setFamilyName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [privacy, setPrivacy] = useState(false);
  const [busy, setBusy] = useState(false);
  const [sent, setSent] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (sent) {
    return (
      <Card accent={theme.colors.success}>
        <Text style={{ color: theme.colors.text, fontSize: 16 }}>{t('events.guest.sent')}</Text>
      </Card>
    );
  }

  const valid = givenName.trim() && familyName.trim() && (email.trim() || phone.trim()) && privacy;
  const send = async () => {
    setBusy(true);
    setError(null);
    try {
      unwrap(
        await api.POST('/api/events/{eventId}/guest-requests', {
          params: { path: { eventId } },
          body: {
            givenName: givenName.trim(),
            familyName: familyName.trim(),
            email: email.trim() || null,
            phone: phone.trim() || null,
            privacyNoticeAcknowledged: privacy,
          },
        }),
      );
      setSent(true);
    } catch (err) {
      setError(err instanceof ApiError && err.status === 400 ? (err.problem?.title ?? t('common.error')) : t('common.offline'));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <Text style={{ fontSize: 17, fontWeight: '700', color: theme.colors.text }}>{t('events.guest.title')}</Text>
      <Field label={t('events.guest.givenName')} value={givenName} onChangeText={setGivenName} autoComplete="given-name" />
      <Field label={t('events.guest.familyName')} value={familyName} onChangeText={setFamilyName} autoComplete="family-name" />
      <Field label={t('events.guest.email')} value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" autoComplete="email" />
      <Field label={t('events.guest.phone')} value={phone} onChangeText={setPhone} keyboardType="phone-pad" autoComplete="tel" />
      <Pressable
        accessibilityRole="checkbox"
        accessibilityState={{ checked: privacy }}
        onPress={() => setPrivacy(!privacy)}
        style={{ flexDirection: 'row', gap: 10, alignItems: 'center' }}
      >
        <Switch value={privacy} onValueChange={setPrivacy} trackColor={{ true: theme.colors.primary }} />
        <Text style={{ flex: 1, color: theme.colors.text }}>{t('events.guest.privacy')}</Text>
      </Pressable>
      <Button label={t('events.guest.send')} busy={busy} disabled={!valid} onPress={() => void send()} />
      {error && <ErrorText>{error}</ErrorText>}
      <Button label={t('events.guest.orSignIn')} variant="secondary" onPress={() => router.push('/sign-in')} />
    </Card>
  );
}
