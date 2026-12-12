import { describe, expect, it } from 'vitest';
import { createApiClient, getSystemStatus, type SystemStatus } from './index';

const status: SystemStatus = {
  productId: 'ComMP.AF',
  productKey: 'af',
  displayName: 'ComMP-AF',
  theme: 'af',
  status: 'Healthy',
  database: 'Healthy',
  environment: 'Development',
  version: '1.0.0',
  serverTimeUtc: '2026-12-12T09:00:00+00:00',
};

describe('api-client', () => {
  it('calls the status endpoint on the given base URL', async () => {
    let url = '';
    const fetchImpl: typeof fetch = async (input) => {
      url = input instanceof Request ? input.url : String(input);
      return new Response(JSON.stringify(status), { headers: { 'Content-Type': 'application/json' } });
    };

    const result = await getSystemStatus(createApiClient('http://localhost:5080/', fetchImpl));

    expect(url).toBe('http://localhost:5080/api/system/status');
    expect(result.productId).toBe('ComMP.AF');
  });

  it('throws on HTTP errors', async () => {
    const fetchImpl: typeof fetch = async () => new Response('nope', { status: 503 });
    await expect(getSystemStatus(createApiClient('http://x', fetchImpl))).rejects.toThrow('503');
  });
});
