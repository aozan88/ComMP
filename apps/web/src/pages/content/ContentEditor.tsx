import {
  aspectRatios,
  contentChannels,
  contentKinds,
  licenceBases,
  nativeChannels,
  unwrap,
  type ChannelVariant,
  type ContentDetail,
  type EventSummary,
  type MediaAsset,
  type PublishingUnit,
  type SaveContentRequest,
} from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { useNavigate, useParams } from 'react-router';
import { api } from '../../api';
import { theme } from '../../env';
import { formatDateTime, t } from '../../i18n';
import { errorText } from '../people/util';
import { ContentCard } from './ContentCard';
import { useMedia } from './useMedia';

type Call = () => Promise<{ response: Response; error?: unknown; data?: unknown }>;

const emptyForm = (): SaveContentRequest => ({
  kind: 'DailyQuote',
  subOrganizationId: null,
  title: '',
  body: null,
  language: theme.key === 'budox' ? 'de' : 'tr',
  category: null,
  quote: null,
  quoteAuthor: null,
  sourceCredit: null,
  textLicence: 'OwnWork',
  ctaLabel: null,
  ctaUrl: null,
  eventId: null,
  imageAssetId: null,
  channels: [...contentChannels],
  publishFromUtc: null,
  publishUntilUtc: null,
});

const fromDetail = (d: ContentDetail): SaveContentRequest => ({
  kind: d.kind,
  subOrganizationId: d.unit.subOrganizationId ?? null,
  title: d.title,
  body: d.body ?? null,
  language: d.language,
  category: d.category ?? null,
  quote: d.quote ?? null,
  quoteAuthor: d.quoteAuthor ?? null,
  sourceCredit: d.sourceCredit ?? null,
  textLicence: d.textLicence,
  ctaLabel: d.ctaLabel ?? null,
  ctaUrl: d.ctaUrl ?? null,
  eventId: d.eventId ?? null,
  imageAssetId: d.image?.id ?? null,
  channels: d.channels,
  publishFromUtc: d.publishFromUtc ?? null,
  publishUntilUtc: d.publishUntilUtc ?? null,
});

/**
 * Canonical content editor (CONTENT, ARCHITECTURE §8): write once, preview the app and website,
 * prepare channel variants and download the manual posting package.
 */
export function ContentEditor() {
  const { contentId = 'new' } = useParams();
  const navigate = useNavigate();
  const isNew = contentId === 'new';
  const [detail, setDetail] = useState<ContentDetail | null>(null);
  const [form, setForm] = useState<SaveContentRequest>(emptyForm);
  const [units, setUnits] = useState<PublishingUnit[]>([]);
  const [media, setMedia] = useState<MediaAsset[]>([]);
  const [events, setEvents] = useState<EventSummary[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [info, setInfo] = useState<string | null>(null);
  const [mediaKey, setMediaKey] = useState(0);

  useEffect(() => {
    api.GET('/api/content/units').then((r) => setUnits(unwrap(r)), () => undefined);
    api.GET('/api/events').then((r) => setEvents(unwrap(r)), () => undefined);
  }, []);

  useEffect(() => {
    api.GET('/api/manage/media').then(
      (r) => setMedia(unwrap(r)),
      (err: unknown) => setError(errorText(err)),
    );
  }, [mediaKey]);

  useEffect(() => {
    if (isNew) return;
    api.GET('/api/manage/content/{contentId}', { params: { path: { contentId } } }).then(
      (r) => {
        const d = unwrap(r);
        setDetail(d);
        setForm(fromDetail(d));
      },
      (err: unknown) => setError(errorText(err)),
    );
  }, [contentId, isNew]);

  const act = useCallback(async (call: Call, done?: string) => {
    try {
      const d = unwrap(await call()) as ContentDetail;
      setDetail(d);
      setForm(fromDetail(d));
      setInfo(done ?? t.saved);
      setError(null);
    } catch (err) {
      setError(errorText(err));
      setInfo(null);
    }
  }, []);

  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (isNew) {
      try {
        const d = unwrap(await api.POST('/api/manage/content', { body: form }));
        navigate(`/admin/content/${d.id}`);
      } catch (err) {
        setError(errorText(err));
      }
      return;
    }
    await act(() => api.PUT('/api/manage/content/{contentId}', { params: { path: { contentId } }, body: form }));
  }

  const set = <K extends keyof SaveContentRequest>(key: K, value: SaveContentRequest[K]) => setForm((f) => ({ ...f, [key]: value }));
  const text = (v: string) => (v.trim() === '' ? null : v);
  const unit = units.find((u) => (u.subOrganizationId ?? null) === (form.subOrganizationId ?? null)) ?? units[0];
  const image = media.find((m) => m.id === form.imageAssetId) ?? null;
  const imageSrc = useMedia(image?.url);
  const canPublish = detail?.capabilities.canPublish ?? false;

  return (
    <div className="content-editor-page">
      <div className="row">
        <h1>{isNew ? t.newContent : detail?.title}</h1>
        {detail && (
          <div className="row start">
            <span className="badge">{t.contentStatus[detail.status] ?? detail.status}</span>
            {canPublish && detail.status !== 'Archived' && (
              <button onClick={() => void act(() => api.POST('/api/manage/content/{contentId}/publish', { params: { path: { contentId } } }), t.saved)}>
                {t.publish}
              </button>
            )}
            {canPublish && detail.status !== 'Archived' && (
              <button
                className="secondary"
                onClick={() => void act(() => api.POST('/api/manage/content/{contentId}/archive', { params: { path: { contentId } } }))}
              >
                {t.archive}
              </button>
            )}
            {detail.status === 'Published' && (
              <a href={`/c/${detail.id}`} target="_blank" rel="noreferrer">
                {t.publicPage}
              </a>
            )}
          </div>
        )}
      </div>
      {error && <p className="error">{error}</p>}
      {info && <p className="ok-text small">{info}</p>}

      <div className="content-editor">
        <form className="card stack" onSubmit={(e) => void save(e)}>
          <div className="grid2">
            <label>
              {t.kind}
              <select value={form.kind} onChange={(e) => set('kind', e.target.value)}>
                {contentKinds.map((k) => (
                  <option key={k} value={k}>
                    {t.contentKindLabel[k]}
                  </option>
                ))}
              </select>
            </label>
            <label>
              {t.publishingUnit}
              <select value={form.subOrganizationId ?? ''} onChange={(e) => set('subOrganizationId', e.target.value || null)}>
                {units.map((u) => (
                  <option key={u.key} value={u.subOrganizationId ?? ''}>
                    {u.name}
                  </option>
                ))}
              </select>
            </label>
          </div>
          <label>
            {t.title}
            <input value={form.title} onChange={(e) => set('title', e.target.value)} required maxLength={150} />
          </label>
          {form.kind === 'DailyQuote' && (
            <div className="grid2">
              <label>
                {t.quote}
                <textarea rows={2} value={form.quote ?? ''} onChange={(e) => set('quote', text(e.target.value))} required maxLength={500} />
              </label>
              <label>
                {t.quoteAuthor}
                <input value={form.quoteAuthor ?? ''} onChange={(e) => set('quoteAuthor', text(e.target.value))} required maxLength={150} />
              </label>
            </div>
          )}
          {form.kind === 'EventPromo' && (
            <label>
              {t.event}
              <select value={form.eventId ?? ''} onChange={(e) => set('eventId', e.target.value || null)} required>
                <option value="" />
                {events.map((ev) => (
                  <option key={ev.id} value={ev.id}>
                    {ev.title}
                  </option>
                ))}
              </select>
            </label>
          )}
          <label>
            {t.body}
            <textarea rows={4} value={form.body ?? ''} onChange={(e) => set('body', text(e.target.value))} maxLength={4000} />
          </label>
          <div className="grid2">
            <label>
              {t.sourceCredit}
              <input value={form.sourceCredit ?? ''} onChange={(e) => set('sourceCredit', text(e.target.value))} required={form.kind === 'DailyQuote'} />
            </label>
            <label>
              {t.textLicence}
              <select value={form.textLicence} onChange={(e) => set('textLicence', e.target.value)}>
                {licenceBases.map((l) => (
                  <option key={l} value={l}>
                    {t.licenceLabel[l]}
                  </option>
                ))}
              </select>
            </label>
            <label>
              {t.category}
              <input value={form.category ?? ''} onChange={(e) => set('category', text(e.target.value))} maxLength={50} />
            </label>
            <label>
              {t.language}
              <select value={form.language} onChange={(e) => set('language', e.target.value)}>
                <option value="tr">Türkçe</option>
                <option value="de">Deutsch</option>
                <option value="en">English</option>
              </select>
            </label>
            <label>
              {t.ctaLabel}
              <input value={form.ctaLabel ?? ''} onChange={(e) => set('ctaLabel', text(e.target.value))} maxLength={60} />
            </label>
            <label>
              {t.ctaUrl}
              <input value={form.ctaUrl ?? ''} onChange={(e) => set('ctaUrl', text(e.target.value))} placeholder="https://… or /…" />
            </label>
          </div>
          <label>
            {t.image}
            <select value={form.imageAssetId ?? ''} onChange={(e) => set('imageAssetId', e.target.value || null)}>
              <option value="">{t.none}</option>
              {media.map((m) => (
                <option key={m.id} value={m.id}>
                  {m.altText} · {t.licenceLabel[m.licence]}
                </option>
              ))}
            </select>
          </label>
          {image && (
            <p className="muted small">
              {image.creator} · {t.licenceLabel[image.licence]} · {t.allowedChannels}: {image.allowedChannels.map((c) => t.channelLabel[c]).join(', ')}
            </p>
          )}
          <fieldset className="chips">
            <legend>{t.channels}</legend>
            {contentChannels.map((ch) => (
              <label key={ch} className="inline">
                <input
                  type="checkbox"
                  checked={form.channels.includes(ch)}
                  onChange={(e) => set('channels', e.target.checked ? [...form.channels, ch] : form.channels.filter((c) => c !== ch))}
                />
                {t.channelLabel[ch]}
                {image && !image.allowedChannels.includes(ch) && form.channels.includes(ch) && <span className="warn"> ⚠</span>}
              </label>
            ))}
          </fieldset>
          <div className="row start">
            <button type="submit">{isNew ? t.create : t.save}</button>
          </div>
        </form>

        <div className="stack">
          <h2>{t.preview}</h2>
          {unit && (
            <ContentCard
              item={{
                kind: form.kind,
                title: form.title || '…',
                body: form.body,
                quote: form.quote,
                quoteAuthor: form.quoteAuthor,
                sourceCredit: form.sourceCredit,
                ctaLabel: form.ctaLabel,
                ctaUrl: form.ctaUrl,
                unit,
                imageSrc,
                imageAlt: image?.altText,
                imageCredit: image?.creator,
              }}
            />
          )}
          <p className="muted small">
            {nativeChannels.filter((c) => form.channels.includes(c)).map((c) => t.channelLabel[c]).join(' + ')}
          </p>
          <MediaUpload onUploaded={(m) => { setMediaKey((k) => k + 1); set('imageAssetId', m.id); }} onError={setError} />
        </div>
      </div>

      {detail && <Variants detail={detail} unit={detail.unit} onAct={act} />}
      {detail && detail.history.length > 0 && (
        <section className="card">
          <h2>{t.publishHistory}</h2>
          <ul className="plain small">
            {detail.history.map((h, i) => (
              <li key={i}>
                {formatDateTime(h.publishedAtUtc)} · <strong>{t.channelLabel[h.channel]}</strong> · {h.method === 'Native' ? t.native : t.manual}
                {h.publishedByName ? ` · ${h.publishedByName}` : ''}
                {h.externalUrl && (
                  <>
                    {' '}
                    ·{' '}
                    <a href={h.externalUrl} target="_blank" rel="noreferrer">
                      {h.externalUrl}
                    </a>
                  </>
                )}
              </li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
}

function Variants({ detail, unit, onAct }: { detail: ContentDetail; unit: PublishingUnit; onAct: (call: Call, done?: string) => Promise<void> }) {
  const external = detail.channels.filter((c) => !(nativeChannels as readonly string[]).includes(c));
  if (external.length === 0) return null;
  const id = detail.id;
  return (
    <section className="card stack">
      <div className="row">
        <h2>{t.variants}</h2>
        {detail.capabilities.canEdit && (
          <button onClick={() => void onAct(() => api.POST('/api/manage/content/{contentId}/variants/prepare', { params: { path: { contentId: id } } }))}>
            {t.prepareVariants}
          </button>
        )}
      </div>
      <p className="muted small">
        {t.variantsHint} {t.manualHint}
      </p>
      <div className="previews">
        {detail.variants.map((v) => (
          <VariantCard key={`${v.channel}-${v.updatedAtUtc}`} contentId={id} variant={v} unit={unit} canPublish={detail.capabilities.canPublish && detail.status === 'Published'} onAct={onAct} />
        ))}
      </div>
    </section>
  );
}

function VariantCard({
  contentId,
  variant,
  unit,
  canPublish,
  onAct,
}: {
  contentId: string;
  variant: ChannelVariant;
  unit: PublishingUnit;
  canPublish: boolean;
  onAct: (call: Call, done?: string) => Promise<void>;
}) {
  const [caption, setCaption] = useState(variant.caption);
  const [hashtags, setHashtags] = useState(variant.hashtags ?? '');
  const [aspect, setAspect] = useState(variant.aspect);
  const [link, setLink] = useState('');
  const [note, setNote] = useState<string | null>(null);
  const imageSrc = useMedia(variant.imageUrl);
  const path = { contentId, channel: variant.channel };
  const fullText = hashtags ? `${caption}\n\n${hashtags}` : caption;

  async function download() {
    try {
      const r = await api.GET('/api/manage/content/{contentId}/variants/{channel}/package', { params: { path }, parseAs: 'blob' });
      const blob = unwrap(r) as Blob;
      const name = /filename="?([^";]+)"?/.exec(r.response.headers.get('content-disposition') ?? '')?.[1] ?? `${variant.channel}.zip`;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = name;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      setNote(errorText(err));
    }
  }

  return (
    <div className={`social ${variant.channel.toLowerCase()}`}>
      <header style={{ background: unit.primary, color: unit.onPrimary }}>
        <span>{t.channelLabel[variant.channel]}</span>
        <span className="small">
          {t.aspectLabel[variant.aspect]}
          {variant.editedByHand ? ` · ${t.editedByHand}` : ''}
        </span>
      </header>
      {imageSrc && <img src={imageSrc} alt="" />}
      <div className="caption">{fullText}</div>
      {variant.rightsProblem && (
        <p className="warn caption">
          {t.rightsWarning}: {variant.rightsProblem}
        </p>
      )}
      {variant.channel === 'WhatsApp' && <p className="muted small caption">{t.whatsAppHint}</p>}
      <div className="stack caption">
        <label>
          {t.caption}
          <textarea rows={5} value={caption} onChange={(e) => setCaption(e.target.value)} />
        </label>
        <label>
          {t.hashtags}
          <input value={hashtags} onChange={(e) => setHashtags(e.target.value)} />
        </label>
        <label>
          {t.aspect}
          <select value={aspect} onChange={(e) => setAspect(e.target.value)}>
            {aspectRatios.map((a) => (
              <option key={a} value={a}>
                {t.aspectLabel[a]}
              </option>
            ))}
          </select>
        </label>
        <div className="chip-row">
          <button
            className="secondary"
            onClick={() =>
              void onAct(() =>
                api.PUT('/api/manage/content/{contentId}/variants/{channel}', { params: { path }, body: { caption, hashtags: hashtags || null, aspect } }),
              )
            }
          >
            {t.save}
          </button>
          <button
            className="secondary"
            onClick={() => void navigator.clipboard.writeText(fullText).then(() => setNote(t.copied), () => undefined)}
          >
            {t.copyCaption}
          </button>
          <button className="secondary" disabled={!!variant.rightsProblem} onClick={() => void download()}>
            {t.downloadPackage}
          </button>
          {variant.openChannelUrl && (
            <a href={variant.openChannelUrl} target="_blank" rel="noreferrer">
              {t.openChannel}
            </a>
          )}
        </div>
        {canPublish && !variant.rightsProblem && (
          <form
            className="chip-row"
            onSubmit={(e) => {
              e.preventDefault();
              void onAct(() =>
                api.POST('/api/manage/content/{contentId}/variants/{channel}/published', { params: { path }, body: { externalUrl: link || null } }),
              ).then(() => setLink(''));
            }}
          >
            <input placeholder={t.postLink} value={link} onChange={(e) => setLink(e.target.value)} />
            <button type="submit">{t.markPublished}</button>
          </form>
        )}
        {note && <p className="small">{note}</p>}
      </div>
    </div>
  );
}

function MediaUpload({ onUploaded, onError }: { onUploaded: (m: MediaAsset) => void; onError: (e: string) => void }) {
  const [open, setOpen] = useState(false);
  const [channels, setChannels] = useState<string[]>([...contentChannels]);

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    form.set('allowedChannels', channels.join(','));
    // openapi-fetch cannot type a multipart body here; post it through the same client and auth middleware.
    const r = await api.POST('/api/manage/media', { body: form as never, bodySerializer: (b: unknown) => b as FormData });
    if (r.response.ok && r.data) {
      onUploaded(r.data as unknown as MediaAsset);
      setOpen(false);
    } else {
      onError((r.error as { title?: string } | undefined)?.title ?? `HTTP ${r.response.status}`);
    }
  }

  if (!open) {
    return (
      <p>
        <button className="secondary" onClick={() => setOpen(true)}>
          {t.uploadImage}
        </button>
      </p>
    );
  }
  return (
    <form className="card stack" onSubmit={(e) => void submit(e)}>
      <h2>{t.uploadImage}</h2>
      <p className="muted small">{t.uploadHint}</p>
      <input type="file" name="file" accept="image/jpeg,image/png,image/webp" required />
      <div className="grid2">
        <label>
          {t.altText}
          <input name="altText" required />
        </label>
        <label>
          {t.creator}
          <input name="creator" required />
        </label>
        <label>
          {t.licence}
          <select name="licence">
            {licenceBases.map((l) => (
              <option key={l} value={l}>
                {t.licenceLabel[l]}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.evidence}
          <input name="evidenceReference" />
        </label>
        <label>
          {t.licenceDetail}
          <input name="licenceDetail" />
        </label>
        <label>
          {t.reviewOn}
          <input name="reviewOn" type="date" />
        </label>
      </div>
      <fieldset className="chips">
        <legend>{t.allowedChannels}</legend>
        {contentChannels.map((ch) => (
          <label key={ch} className="inline">
            <input
              type="checkbox"
              checked={channels.includes(ch)}
              onChange={(e) => setChannels(e.target.checked ? [...channels, ch] : channels.filter((c) => c !== ch))}
            />
            {t.channelLabel[ch]}
          </label>
        ))}
      </fieldset>
      <div className="row start">
        <button type="submit">{t.upload}</button>
        <button type="button" className="secondary" onClick={() => setOpen(false)}>
          {t.cancel}
        </button>
      </div>
    </form>
  );
}
