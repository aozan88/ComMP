import { createApiClient } from '@commp/api-client';
import { describe, expect, it, vi } from 'vitest';
import { bearerMiddleware } from './bearer';

const ok = () => new Response(JSON.stringify({ status: 'Healthy' }), { status: 200, headers: { 'Content-Type': 'application/json' } });

describe('bearerMiddleware', () => {
  it('sends no Authorization header in guest mode', async () => {
    const fetchImpl = vi.fn(async (_: Request) => ok());
    const client = createApiClient('http://api.test', fetchImpl as unknown as typeof fetch);
    client.use(bearerMiddleware({ getAccessToken: async () => null, forceRefresh: async () => null }, fetchImpl as unknown as typeof fetch));

    await client.GET('/api/system/status');

    expect(fetchImpl.mock.calls[0]![0].headers.get('Authorization')).toBeNull();
  });

  it('refreshes once after a 401 and repeats the request with the new token', async () => {
    const seen: (string | null)[] = [];
    const fetchImpl = vi.fn(async (request: Request) => {
      seen.push(request.headers.get('Authorization'));
      return seen.length === 1 ? new Response(null, { status: 401 }) : ok();
    });
    const source = { getAccessToken: vi.fn(async () => 'old'), forceRefresh: vi.fn(async () => 'new') };
    const client = createApiClient('http://api.test', fetchImpl as unknown as typeof fetch);
    client.use(bearerMiddleware(source, fetchImpl as unknown as typeof fetch));

    const { response } = await client.GET('/api/system/status');

    expect(response.status).toBe(200);
    expect(seen).toEqual(['Bearer old', 'Bearer new']);
    expect(source.forceRefresh).toHaveBeenCalledTimes(1);
  });

  it('returns the 401 when the refresh is rejected', async () => {
    const fetchImpl = vi.fn(async () => new Response(null, { status: 401 }));
    const client = createApiClient('http://api.test', fetchImpl as unknown as typeof fetch);
    client.use(bearerMiddleware({ getAccessToken: async () => 'old', forceRefresh: async () => null }, fetchImpl as unknown as typeof fetch));

    const { response } = await client.GET('/api/system/status');

    expect(response.status).toBe(401);
    expect(fetchImpl).toHaveBeenCalledTimes(1);
  });
});
