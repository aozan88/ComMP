import type { EventSummary } from '@commp/api-client';
import { router } from 'expo-router';
import { Pressable, Text, View } from 'react-native';
import { translateOptional } from '../i18n';
import { locale, t, theme, timeZone } from '../product';
import { Badge, Card, Muted } from '../ui';
import { formatDateTime, toInt } from './logic';

export function EventCard({ event, status }: { event: EventSummary; status?: string | null }) {
  const seatsLeft = toInt(event.seatsLeft);
  const mine = status ?? event.myRegistrationStatus;
  return (
    <Pressable accessibilityRole="link" onPress={() => router.push({ pathname: '/events/[id]', params: { id: event.id } })}>
      {({ pressed }) => (
        <View style={{ opacity: pressed ? 0.8 : 1 }}>
          <Card accent={mine === 'Invited' ? theme.colors.accent : mine === 'Confirmed' ? theme.colors.success : undefined}>
            <Text style={{ fontSize: 17, fontWeight: '700', color: theme.colors.text }}>{event.title}</Text>
            <Muted>
              {formatDateTime(event.startsAtUtc, locale, timeZone)}
              {event.location ? ` · ${event.location}` : ''}
            </Muted>
            <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
              {event.subOrganizationName && <Badge tone="muted" label={event.subOrganizationName} />}
              {event.visibility !== 'Public' && <Badge tone="muted" label={translateOptional(locale, `visibility.${event.visibility}`, event.visibility)} />}
              {mine && mine !== 'Cancelled' && <Badge tone="accent" label={translateOptional(locale, `reg.${mine}`, mine)} />}
              {event.status === 'Cancelled' && <Badge tone="muted" label={t('events.reason.cancelled')} />}
              {seatsLeft !== null && event.status !== 'Cancelled' && (
                <Badge tone="primary" label={seatsLeft === 0 ? t('events.full') : `${t('events.seatsLeft')}: ${seatsLeft}`} />
              )}
            </View>
          </Card>
        </View>
      )}
    </Pressable>
  );
}
