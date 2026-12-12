import { createApiClient, getSystemStatus, type SystemStatus } from '@commp/api-client';
import { useEffect, useState } from 'react';
import { apiUrl } from './env';

const client = createApiClient(apiUrl);

export type StatusState =
  | { kind: 'loading' }
  | { kind: 'ok'; status: SystemStatus }
  | { kind: 'error'; message: string };

export function useSystemStatus(): StatusState {
  const [state, setState] = useState<StatusState>({ kind: 'loading' });

  useEffect(() => {
    const controller = new AbortController();
    getSystemStatus(client, controller.signal)
      .then((status) => setState({ kind: 'ok', status }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setState({ kind: 'error', message: error instanceof Error ? error.message : String(error) });
        }
      });
    return () => controller.abort();
  }, []);

  return state;
}
