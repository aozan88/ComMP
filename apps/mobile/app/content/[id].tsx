import { unwrap } from '@commp/api-client';
import { Stack, useLocalSearchParams } from 'expo-router';
import { api } from '../../src/client';
import { ContentCard } from '../../src/content/ContentCard';
import { useLoad } from '../../src/useLoad';
import { Loading, LoadError, Screen } from '../../src/ui';

export default function ContentDetail() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const item = useLoad((signal) => api.GET('/api/content/{contentId}', { params: { path: { contentId: id } }, signal }).then(unwrap), id);

  return (
    <Screen refreshing={false} onRefresh={item.reload}>
      {item.state.kind === 'loading' && <Loading />}
      {item.state.kind === 'error' && <LoadError onRetry={item.reload} />}
      {item.state.kind === 'ok' && (
        <>
          <Stack.Screen options={{ title: item.state.data.unit.name }} />
          <ContentCard item={item.state.data} full />
        </>
      )}
    </Screen>
  );
}
