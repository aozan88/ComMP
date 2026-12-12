import createClient from 'openapi-fetch';
import type { components, paths } from './schema';

export type { components, paths } from './schema';
export type SystemStatus = components['schemas']['SystemStatus'];

export type ApiClient = ReturnType<typeof createApiClient>;

/** Creates a client for one product's API. The base URL is that product's API, never the other one's. */
export function createApiClient(baseUrl: string, fetchImpl?: typeof fetch) {
  return createClient<paths>({ baseUrl: baseUrl.replace(/\/+$/, ''), fetch: fetchImpl });
}

export async function getSystemStatus(client: ApiClient, signal?: AbortSignal): Promise<SystemStatus> {
  const { data, response } = await client.GET('/api/system/status', { signal });
  if (!response.ok || data === undefined) {
    throw new Error(`System status request failed with HTTP ${response.status}`);
  }
  return data;
}
