import { unwrap, type ContentSummary } from '@commp/api-client';
import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { api } from '../../api';
import { formatDateTime, t } from '../../i18n';
import { useSession } from '../../session';
import { errorText } from '../people/util';

/** Editor's list of canonical items (needs Content.Edit; a relationship alone is not enough). */
export function ContentList() {
  const [items, setItems] = useState<ContentSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const { can } = useSession();

  useEffect(() => {
    api.GET('/api/manage/content').then(
      (r) => setItems(unwrap(r)),
      (err: unknown) => setError(errorText(err)),
    );
  }, []);

  return (
    <div className="finance">
      <div className="row">
        <h1>{t.content}</h1>
        {can('Content.Edit') && (
          <Link to="/admin/content/new">
            <button>{t.newContent}</button>
          </Link>
        )}
      </div>
      {!can('Content.Edit') && <p className="error">{t.forbidden}</p>}
      {error && <p className="error">{error}</p>}
      {items && items.length === 0 && <p className="muted">{t.noContent}</p>}
      {items && items.length > 0 && (
        <table className="table">
          <thead>
            <tr>
              <th>{t.title}</th>
              <th>{t.publishingUnit}</th>
              <th>{t.kind}</th>
              <th>{t.channels}</th>
              <th>{t.status}</th>
              <th>{t.when}</th>
            </tr>
          </thead>
          <tbody>
            {items.map((c) => (
              <tr key={c.id}>
                <td>
                  <Link to={`/admin/content/${c.id}`}>{c.title}</Link>
                </td>
                <td>
                  <span className="badge" style={{ background: c.unit.primary, color: c.unit.onPrimary }}>
                    {c.unit.name}
                  </span>
                </td>
                <td>{t.contentKindLabel[c.kind] ?? c.kind}</td>
                <td className="small">{c.channels.map((ch) => t.channelLabel[ch] ?? ch).join(', ')}</td>
                <td>{t.contentStatus[c.status] ?? c.status}</td>
                <td className="small">{formatDateTime(c.updatedAtUtc)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}
