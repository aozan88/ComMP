import { theme } from './env';
import { useSystemStatus } from './useSystemStatus';

export function StatusCard() {
  const state = useSystemStatus();

  if (state.kind === 'loading') {
    return <section className="card">API kontrol ediliyor…</section>;
  }
  if (state.kind === 'error') {
    return (
      <section className="card bad" role="alert">
        API unreachable: {state.message}
      </section>
    );
  }

  const { status } = state;
  const sameProduct = status.productKey === theme.key;
  const healthy = sameProduct && status.status === 'Healthy';
  return (
    <section className={`card ${healthy ? 'ok' : 'bad'}`} data-testid="api-status">
      <h2>API: {status.displayName}</h2>
      {!sameProduct && <p role="alert">This web build is {theme.displayName} but the API is {status.displayName}.</p>}
      <dl>
        <dt>Status</dt>
        <dd>{status.status}</dd>
        <dt>Database</dt>
        <dd>{status.database}</dd>
        <dt>Environment</dt>
        <dd>{status.environment}</dd>
        <dt>Version</dt>
        <dd>{status.version}</dd>
      </dl>
    </section>
  );
}
