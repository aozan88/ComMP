import { getSystemStatus, type SystemStatus } from '@commp/api-client';
import { useCallback, useEffect, useState } from 'react';
import { Text } from 'react-native';
import { api } from '../../src/client';
import { apiUrl, t, theme } from '../../src/product';
import { Card, ErrorText, Loading, Muted, Screen, SectionTitle, Title } from '../../src/ui';

type State = { kind: 'loading' } | { kind: 'ok'; status: SystemStatus } | { kind: 'error'; message: string };

export default function Home() {
  const [state, setState] = useState<State>({ kind: 'loading' });

  const load = useCallback((signal?: AbortSignal) => {
    getSystemStatus(api, signal)
      .then((status) => setState({ kind: 'ok', status }))
      .catch((error: unknown) => {
        if (!signal?.aborted) {
          setState({ kind: 'error', message: error instanceof Error ? error.message : String(error) });
        }
      });
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
  }, [load]);

  const healthy = state.kind === 'ok' && state.status.productKey === theme.key && state.status.status === 'Healthy';

  return (
    <Screen refreshing={state.kind === 'loading'} onRefresh={() => { setState({ kind: 'loading' }); load(); }}>
      <Title>{theme.displayName}</Title>
      <Muted>{theme.tagline}</Muted>

      <SectionTitle>{t('home.status')}</SectionTitle>
      <Card accent={healthy ? theme.colors.success : theme.colors.danger}>
        {state.kind === 'loading' && <Loading />}
        {state.kind === 'error' && (
          <ErrorText>
            {t('home.apiUnreachable')} ({apiUrl}): {state.message}
          </ErrorText>
        )}
        {state.kind === 'ok' && (
          <>
            {state.status.productKey !== theme.key && <ErrorText>{t('home.wrongProduct')}</ErrorText>}
            <Text>API: {state.status.displayName} · {state.status.status}</Text>
            <Text>Database: {state.status.database}</Text>
            <Text>Version: {state.status.version}</Text>
          </>
        )}
      </Card>
    </Screen>
  );
}
