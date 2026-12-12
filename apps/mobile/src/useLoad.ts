import { useCallback, useEffect, useRef, useState } from 'react';

export type LoadState<T> = { kind: 'loading' } | { kind: 'ok'; data: T } | { kind: 'error'; error: unknown };

/**
 * Loads data on mount, when `key` changes and on reload(); aborts the request when
 * the screen goes away. `load` may change between renders: the latest one is used.
 */
export function useLoad<T>(load: (signal: AbortSignal) => Promise<T>, key = '') {
  const [state, setState] = useState<LoadState<T>>({ kind: 'loading' });
  const [version, setVersion] = useState(0);
  const latest = useRef(load);

  useEffect(() => {
    latest.current = load;
  });

  useEffect(() => {
    const controller = new AbortController();
    latest
      .current(controller.signal)
      .then((data) => {
        if (!controller.signal.aborted) setState({ kind: 'ok', data });
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setState({ kind: 'error', error });
      });
    return () => controller.abort();
  }, [key, version]);

  /** Keeps showing current data while it reloads (pull to refresh); shows a spinner after an error. */
  const reload = useCallback(() => {
    setState((previous) => (previous.kind === 'ok' ? previous : { kind: 'loading' }));
    setVersion((v) => v + 1);
  }, []);

  const setData = useCallback((data: T) => setState({ kind: 'ok', data }), []);

  return { state, reload, setData };
}
