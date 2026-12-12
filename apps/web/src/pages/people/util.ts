import { ApiError } from '@commp/api-client';
import { t } from '../../i18n';

export function errorText(err: unknown): string {
  if (err instanceof ApiError) {
    if (err.status === 403) return t.forbidden;
    if (err.status === 404) return t.notFound;
    return err.message;
  }
  return String(err);
}

export function choiceLabel(list: { key: string; label: string }[] | undefined, key: string | null | undefined): string {
  if (!key) return '—';
  return list?.find((c) => c.key === key)?.label ?? key;
}
