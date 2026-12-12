import { unwrap, type PublicContent } from '@commp/api-client';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { api } from '../../api';
import { formatDateTime, t } from '../../i18n';
import { errorText } from '../people/util';
import { ContentCard, toCard } from './ContentCard';

/** The public website page of one item (/c/:id). */
export function ContentPage() {
  const { contentId = '' } = useParams();
  const [item, setItem] = useState<PublicContent | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api.GET('/api/content/{contentId}', { params: { path: { contentId } } }).then(
      (r) => {
        const c = unwrap(r);
        setItem(c);
        document.title = `${c.title} · ${c.unit.name}`;
      },
      (err: unknown) => setError(errorText(err)),
    );
  }, [contentId]);

  return (
    <div className="narrow-wide">
      <p>
        <Link to="/">← {t.backHome}</Link>
      </p>
      {error && <p className="error">{error}</p>}
      {item && (
        <>
          <ContentCard item={toCard(item)} full />
          <p className="muted small">{formatDateTime(item.publishedAtUtc)}</p>
        </>
      )}
    </div>
  );
}
