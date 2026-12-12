import type { PublicContent, PublishingUnit } from '@commp/api-client';
import type { CSSProperties, ReactNode } from 'react';
import { Link } from 'react-router';
import { apiUrl } from '../../env';
import { t } from '../../i18n';

export const mediaSrc = (path: string) => `${apiUrl.replace(/\/+$/, '')}${path}`;

/** Branding follows the publishing unit (D-17): AF and GEA items look different on the same page. */
export function unitStyle(unit: PublishingUnit): CSSProperties {
  return { '--unit-primary': unit.primary, '--unit-on-primary': unit.onPrimary, '--unit-accent': unit.accent } as CSSProperties;
}

type CardItem = Pick<PublicContent, 'kind' | 'title' | 'body' | 'quote' | 'quoteAuthor' | 'sourceCredit' | 'ctaLabel' | 'ctaUrl' | 'unit'> & {
  id?: string;
  imageSrc?: string | null;
  imageAlt?: string;
  imageCredit?: string;
};

/** One item as the app feed and the website show it. Also used as the editor's preview. */
export function ContentCard({ item, full = false, footer }: { item: CardItem; full?: boolean; footer?: ReactNode }) {
  const quote = item.kind === 'DailyQuote' && item.quote;
  const body = item.body && !full && item.body.length > 220 ? `${item.body.slice(0, 217)}…` : item.body;
  return (
    <article className={`content-card kind-${item.kind}`} style={unitStyle(item.unit)}>
      <header className="unit-bar">
        <span>{item.unit.name}</span>
        <span className="small">{t.contentKindLabel[item.kind] ?? item.kind}</span>
      </header>
      {item.imageSrc && <img src={item.imageSrc} alt={item.imageAlt ?? ''} className={quote ? 'portrait' : 'cover'} />}
      <div className="content-body">
        {quote ? (
          <blockquote>
            <p>“{item.quote}”</p>
            <footer>— {item.quoteAuthor}</footer>
          </blockquote>
        ) : (
          <h3>{item.title}</h3>
        )}
        {body && <p className="small">{body}</p>}
        {item.sourceCredit && (
          <p className="muted small">
            {t.sourceCredit}: {item.sourceCredit}
          </p>
        )}
        {item.imageCredit && (
          <p className="muted small">
            {t.image}: {item.imageCredit}
          </p>
        )}
        <div className="row start">
          {item.ctaLabel && item.ctaUrl && (
            <a className="cta" href={item.ctaUrl}>
              {item.ctaLabel}
            </a>
          )}
          {!full && item.id && <Link to={`/c/${item.id}`}>{t.readMore}</Link>}
        </div>
        {footer}
      </div>
    </article>
  );
}

export function toCard(c: PublicContent): CardItem {
  return { ...c, imageSrc: c.image ? mediaSrc(c.image.url) : null, imageAlt: c.image?.altText, imageCredit: c.image?.credit };
}
