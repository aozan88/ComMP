import { ApiError, unwrap, type AuditEvent } from '@commp/api-client';
import { useEffect, useState } from 'react';
import { api } from '../../api';
import { formatDateTime, t } from '../../i18n';

export function AuditLog() {
  const [events, setEvents] = useState<AuditEvent[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api.GET('/api/admin/audit', { params: { query: { take: 200 } } }).then(
      (r) => setEvents(unwrap(r)),
      (err: unknown) => setError(err instanceof ApiError && err.status === 403 ? t.forbidden : String(err)),
    );
  }, []);

  return (
    <>
      <h1>{t.audit}</h1>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {events === null && !error && <p className="muted">{t.loading}</p>}
      {events && (
        <table className="table">
          <thead>
            <tr>
              <th>{t.when}</th>
              <th>{t.who}</th>
              <th>{t.action}</th>
              <th>{t.details}</th>
            </tr>
          </thead>
          <tbody>
            {events.map((e) => (
              <tr key={e.id}>
                <td>{formatDateTime(e.occurredAtUtc)}</td>
                <td>{e.actorName ?? '—'}</td>
                <td>
                  <code>{e.action}</code>
                </td>
                <td className="small">{e.summary}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}
