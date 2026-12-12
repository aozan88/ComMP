import type { ApiClient } from '@commp/api-client';

type Middleware = Parameters<ApiClient['use']>[0];

export interface AccessTokenSource {
  getAccessToken(): Promise<string | null>;
  forceRefresh(): Promise<string | null>;
}

/**
 * Adds the bearer token to every request and, after a 401, refreshes once and
 * repeats the request. Requests made while signed out go without a token (guest mode).
 */
export function bearerMiddleware(source: AccessTokenSource, fetchImpl: typeof fetch = fetch): Middleware {
  const retries = new WeakMap<Request, Request>();

  return {
    async onRequest({ request }) {
      const token = await source.getAccessToken();
      if (!token) return undefined;
      request.headers.set('Authorization', `Bearer ${token}`);
      retries.set(request, request.clone());
      return request;
    },
    async onResponse({ request, response }) {
      const copy = retries.get(request);
      if (response.status !== 401 || !copy) return undefined;
      const token = await source.forceRefresh();
      if (!token) return undefined;
      copy.headers.set('Authorization', `Bearer ${token}`);
      return fetchImpl(copy);
    },
  };
}
