import { unwrap, type Course, type EventSummary, type MyEnrolment, type MyRegistration } from '@commp/api-client';
import { router, useFocusEffect } from 'expo-router';
import { useCallback, useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { useAuth } from '../../src/auth/AuthProvider';
import { api } from '../../src/client';
import { EventCard } from '../../src/events/EventCard';
import { formatDate, sortByStart } from '../../src/events/logic';
import { translateOptional } from '../../src/i18n';
import { locale, t, theme } from '../../src/product';
import { useLoad } from '../../src/useLoad';
import { Badge, Button, Card, Loading, LoadError, Muted, Screen, SectionTitle } from '../../src/ui';

type Segment = 'upcoming' | 'mine' | 'courses';

export default function Events() {
  const { status } = useAuth();
  const signedIn = status === 'signedIn';
  const [segment, setSegment] = useState<Segment>('upcoming');

  // Signed-in users see their own registration status on each event; reload when that changes.
  const events = useLoad((signal) => api.GET('/api/events', { signal }).then(unwrap), status);
  const mine = useLoad(
    (signal): Promise<{ events: MyRegistration[]; courses: MyEnrolment[] }> =>
      signedIn
        ? Promise.all([api.GET('/api/me/events', { signal }).then(unwrap), api.GET('/api/me/courses', { signal }).then(unwrap)]).then(
            ([e, c]) => ({ events: e, courses: c }),
          )
        : Promise.resolve({ events: [], courses: [] }),
    status,
  );
  const courses = useLoad((signal) => api.GET('/api/courses', { signal }).then(unwrap));

  // Coming back from an event detail: show the registration the user just made.
  const { reload: reloadEvents } = events;
  const { reload: reloadMine } = mine;
  useFocusEffect(
    useCallback(() => {
      reloadEvents();
      reloadMine();
    }, [reloadEvents, reloadMine]),
  );

  const refresh = () => {
    events.reload();
    mine.reload();
    courses.reload();
  };

  return (
    <Screen refreshing={false} onRefresh={refresh}>
      <Segments value={segment} onChange={setSegment} />

      {segment === 'upcoming' && (
        <>
          {!signedIn && status !== 'restoring' && <Muted>{t('events.guestNote')}</Muted>}
          <EventList state={events.state} onRetry={events.reload} />
        </>
      )}

      {segment === 'mine' &&
        (!signedIn ? (
          <SignInPrompt />
        ) : mine.state.kind === 'loading' ? (
          <Loading />
        ) : mine.state.kind === 'error' ? (
          <LoadError onRetry={mine.reload} />
        ) : mine.state.data.events.length === 0 ? (
          <Muted>{t('events.mineEmpty')}</Muted>
        ) : (
          sortByStart(mine.state.data.events.map((r) => ({ ...r, startsAtUtc: r.event.startsAtUtc }))).map((r) => (
            <EventCard key={r.registrationId} event={r.event} status={r.status} />
          ))
        ))}

      {segment === 'courses' && (
        <>
          {signedIn && mine.state.kind === 'ok' && (
            <>
              <SectionTitle>{t('courses.mine')}</SectionTitle>
              {mine.state.data.courses.length === 0 ? (
                <Muted>{t('courses.mineEmpty')}</Muted>
              ) : (
                mine.state.data.courses.map((e) => <CourseCard key={e.enrolmentId} course={e.course} status={e.status} />)
              )}
            </>
          )}
          <SectionTitle>{t('courses.open')}</SectionTitle>
          {courses.state.kind === 'loading' ? (
            <Loading />
          ) : courses.state.kind === 'error' ? (
            <LoadError onRetry={courses.reload} />
          ) : courses.state.data.length === 0 ? (
            <Muted>{t('courses.empty')}</Muted>
          ) : (
            <>
              {courses.state.data.map((c) => (
                <CourseCard key={c.id} course={c} />
              ))}
              <Muted>{t('courses.howToEnrol')}</Muted>
            </>
          )}
        </>
      )}
    </Screen>
  );
}

function EventList({ state, onRetry }: { state: ReturnType<typeof useLoad<EventSummary[]>>['state']; onRetry: () => void }) {
  if (state.kind === 'loading') return <Loading />;
  if (state.kind === 'error') return <LoadError onRetry={onRetry} />;
  if (state.data.length === 0) return <Muted>{t('events.empty')}</Muted>;
  return (
    <>
      {sortByStart(state.data).map((e) => (
        <EventCard key={e.id} event={e} />
      ))}
    </>
  );
}

function CourseCard({ course, status }: { course: Course; status?: string }) {
  return (
    <Card accent={status === 'Active' ? theme.colors.success : undefined}>
      <Text style={{ fontSize: 17, fontWeight: '700', color: theme.colors.text }}>{course.title}</Text>
      {course.schedule && <Muted>{course.schedule}</Muted>}
      <Muted>
        {t('courses.starts')}: {formatDate(course.startsOn, locale)} · {course.branchName}
      </Muted>
      {course.instructorName && (
        <Muted>
          {t('courses.instructor')}: {course.instructorName}
        </Muted>
      )}
      {status && <Badge tone="accent" label={translateOptional(locale, `enrol.${status}`, status)} />}
    </Card>
  );
}

function SignInPrompt() {
  return (
    <Card>
      <Muted>{t('auth.signInPrompt')}</Muted>
      <Button label={t('auth.title')} onPress={() => router.push('/sign-in')} />
    </Card>
  );
}

function Segments({ value, onChange }: { value: Segment; onChange: (s: Segment) => void }) {
  const items: { key: Segment; label: string }[] = [
    { key: 'upcoming', label: t('events.upcoming') },
    { key: 'mine', label: t('events.mine') },
    { key: 'courses', label: t('events.courses') },
  ];
  return (
    <View accessibilityRole="tablist" style={{ flexDirection: 'row', borderRadius: theme.radius, borderWidth: 1, borderColor: theme.colors.primary, overflow: 'hidden' }}>
      {items.map((item) => {
        const active = item.key === value;
        return (
          <Pressable
            key={item.key}
            accessibilityRole="tab"
            accessibilityState={{ selected: active }}
            onPress={() => onChange(item.key)}
            style={{ flex: 1, paddingVertical: 10, alignItems: 'center', backgroundColor: active ? theme.colors.primary : theme.colors.surface }}
          >
            <Text style={{ color: active ? theme.colors.onPrimary : theme.colors.primary, fontWeight: '600', textAlign: 'center' }}>{item.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}
