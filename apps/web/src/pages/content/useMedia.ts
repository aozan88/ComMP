import { useEffect, useState } from 'react';
import { api } from '../../api';

/**
 * Loads an image through the API with the editor's token (drafts are not public), as an object URL.
 * `path` is the API's media path, e.g. /api/media/{id}/portrait.
 */
export function useMedia(path: string | null | undefined): string | null {
  const [url, setUrl] = useState<string | null>(null);
  useEffect(() => {
    if (!path) return;
    const [, assetId, rendition] = /^\/api\/media\/([^/]+)\/([^/]+)$/.exec(path) ?? [];
    if (!assetId || !rendition) return;
    let objectUrl: string | null = null;
    let active = true;
    api
      .GET('/api/media/{assetId}/{rendition}', { params: { path: { assetId, rendition } }, parseAs: 'blob' })
      .then((r) => {
        if (!active || !r.response.ok || !r.data) return;
        objectUrl = URL.createObjectURL(r.data as Blob);
        setUrl(objectUrl);
      })
      .catch(() => undefined);
    return () => {
      active = false;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [path]);
  return path ? url : null;
}
