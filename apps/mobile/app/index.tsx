import { getSystemStatus, type SystemStatus } from '@commp/api-client';
import { useCallback, useEffect, useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { api, apiUrl, theme } from '../src/product';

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
    <ScrollView contentContainerStyle={styles.page}>
      <Text style={[styles.title, { color: theme.colors.primary }]}>{theme.displayName}</Text>
      <Text style={[styles.muted, { color: theme.colors.muted }]}>{theme.tagline}</Text>

      <View
        style={[
          styles.card,
          { backgroundColor: theme.colors.surface, borderRadius: theme.radius },
          { borderLeftColor: healthy ? theme.colors.success : theme.colors.danger },
        ]}
      >
        {state.kind === 'loading' && <ActivityIndicator color={theme.colors.primary} />}
        {state.kind === 'error' && (
          <Text style={{ color: theme.colors.danger }}>
            API unreachable at {apiUrl}: {state.message}
          </Text>
        )}
        {state.kind === 'ok' && (
          <>
            <Text style={styles.cardTitle}>API: {state.status.displayName}</Text>
            {state.status.productKey !== theme.key && (
              <Text style={{ color: theme.colors.danger }}>This app is {theme.displayName}; the API is another product.</Text>
            )}
            <Text>Status: {state.status.status}</Text>
            <Text>Database: {state.status.database}</Text>
            <Text>Version: {state.status.version}</Text>
          </>
        )}
      </View>

      <Pressable
        accessibilityRole="button"
        onPress={() => {
          setState({ kind: 'loading' });
          load();
        }}
        style={[styles.button, { backgroundColor: theme.colors.primary, borderRadius: theme.radius }]}
      >
        <Text style={{ color: theme.colors.onPrimary, fontWeight: '600' }}>Refresh</Text>
      </Pressable>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { padding: 24, gap: 12 },
  title: { fontSize: 28, fontWeight: '700' },
  muted: { fontSize: 15 },
  card: { padding: 16, gap: 4, borderLeftWidth: 6, marginTop: 12 },
  cardTitle: { fontSize: 17, fontWeight: '600', marginBottom: 4 },
  button: { alignItems: 'center', paddingVertical: 12, marginTop: 8 },
});
