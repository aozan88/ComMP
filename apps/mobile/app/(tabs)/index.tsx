import { getSystemStatus, unwrap } from '@commp/api-client';
import { Text } from 'react-native';
import { api } from '../../src/client';
import { ContentCard } from '../../src/content/ContentCard';
import { orderFeed } from '../../src/content/logic';
import { t, theme } from '../../src/product';
import { useLoad } from '../../src/useLoad';
import { Loading, LoadError, Muted, Screen, SectionTitle } from '../../src/ui';

/** Guest-first home: the daily quote, then the app feed (slice F). */
export default function Home() {
  const feed = useLoad((signal) => api.GET('/api/content/feed', { params: { query: { channel: 'App', take: 30 } }, signal }).then(unwrap));
  const status = useLoad((signal) => getSystemStatus(api, signal));

  const refresh = () => {
    feed.reload();
    status.reload();
  };

  const ordered = feed.state.kind === 'ok' ? orderFeed(feed.state.data) : null;

  return (
    <Screen refreshing={false} onRefresh={refresh}>
      {feed.state.kind === 'loading' && <Loading />}
      {feed.state.kind === 'error' && <LoadError onRetry={feed.reload} />}
      {ordered && (
        <>
          {ordered.quote && (
            <>
              <SectionTitle>{t('feed.today')}</SectionTitle>
              <ContentCard item={ordered.quote} />
            </>
          )}
          {ordered.rest.length > 0 && <SectionTitle>{t('feed.latest')}</SectionTitle>}
          {ordered.rest.map((item) => (
            <ContentCard key={item.id} item={item} />
          ))}
          {!ordered.quote && ordered.rest.length === 0 && <Muted>{t('feed.empty')}</Muted>}
        </>
      )}

      {/* Small diagnostics line for demos: which API and product this build talks to. */}
      <Text style={{ color: theme.colors.muted, fontSize: 12, marginTop: 16 }}>
        {status.state.kind === 'ok'
          ? `${status.state.data.displayName} · ${status.state.data.status} · v${status.state.data.version}${status.state.data.productKey !== theme.key ? ` · ${t('home.wrongProduct')}` : ''}`
          : status.state.kind === 'error'
            ? t('home.apiUnreachable')
            : ''}
      </Text>
    </Screen>
  );
}
