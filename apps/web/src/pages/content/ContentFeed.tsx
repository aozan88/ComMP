import { unwrap, type PublicContent } from '@commp/api-client';
import { useEffect, useState } from 'react';
import { api } from '../../api';
import { t } from '../../i18n';
import { ContentCard, toCard } from './ContentCard';

/** Public website feed (channel Website): the daily quote first, then the newest items. */
export function ContentFeed() {
  const [items, setItems] = useState<PublicContent[] | null>(null);

  useEffect(() => {
    api.GET('/api/content/feed', { params: { query: { channel: 'Website', take: 7 } } }).then(
      (r) => setItems(unwrap(r)),
      () => setItems([]),
    );
  }, []);

  if (!items || items.length === 0) return null;
  const quote = items.find((i) => i.kind === 'DailyQuote');
  const rest = items.filter((i) => i !== quote);
  return (
    <section className="feed">
      {quote && (
        <div className="today">
          <h2>{t.fromToday}</h2>
          <ContentCard item={toCard(quote)} />
        </div>
      )}
      <div className="event-grid">
        {rest.map((c) => (
          <ContentCard key={c.id} item={toCard(c)} />
        ))}
      </div>
    </section>
  );
}
