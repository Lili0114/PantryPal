import { afterEach, describe, expect, it, vi } from 'vitest';
import { configSchema, KitchenClient } from '../src/client.js';

const token = 'a'.repeat(64);
afterEach(() => vi.unstubAllGlobals());
describe('local-only MCP boundary', () => {
  it('rejects remote origins and credentials in URLs', () => {
    for (const baseUrl of ['https://example.com', 'http://localhost.evil.test', 'http://user:secret@localhost', 'http://127.0.0.1/private'])
      expect(configSchema.safeParse({ baseUrl, token }).success).toBe(false);
  });
  it('accepts the loopback API', () => expect(configSchema.safeParse({ baseUrl: 'http://127.0.0.1:5050', token }).success).toBe(true));
  it('requires a valid token', () => expect(configSchema.safeParse({ baseUrl: 'http://localhost:5050', token: '' }).success).toBe(false));
  it('authenticates reads and refuses redirects', async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response('{"items":[]}', { status: 200 }));
    vi.stubGlobal('fetch', fetchMock);
    const client = new KitchenClient({ baseUrl: 'http://127.0.0.1:5050', token });
    expect(await client.get('/api/pantry/items')).toEqual({ items: [] });
    expect(fetchMock.mock.calls[0][1]).toMatchObject({ headers: { Authorization: `Bearer ${token}` }, redirect: 'error' });
  });
  it('surfaces unauthorized requests without leaking tokens', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('', { status: 401 })));
    await expect(new KitchenClient({ baseUrl: 'http://localhost:5050', token }).get('/api/pantry/items')).rejects.toThrow('HTTP 401');
  });
  it('rejects paths outside the backend API', async () => {
    await expect(new KitchenClient({ baseUrl: 'http://localhost:5050', token }).get('//example.com')).rejects.toThrow('Invalid API path');
  });
});
