import { z } from 'zod';

export const configSchema = z.object({
  baseUrl: z.string().url().refine(value => {
    const url = new URL(value);
    return ['http:', 'https:'].includes(url.protocol) && ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname)
      && !url.username && !url.password && !url.search && !url.hash && url.pathname === '/';
  }, 'MCP only connects to a loopback PantryPal API origin.'),
  token: z.string().regex(/^[a-fA-F0-9]{64}$/, 'Use a read-only token from PantryPal Settings.')
});

export class KitchenClient {
  private config: z.infer<typeof configSchema>;
  constructor(config: z.input<typeof configSchema>) { this.config = configSchema.parse(config); }
  async get(path: string): Promise<unknown> {
    if (!path.startsWith('/api/') || path.includes('..')) throw new Error('Invalid API path.');
    const response = await fetch(new URL(path, this.config.baseUrl), {
      headers: { Authorization: `Bearer ${this.config.token}`, Accept: 'application/json' },
      signal: AbortSignal.timeout(10000), redirect: 'error'
    });
    if (!response.ok) throw new Error(`PantryPal returned HTTP ${response.status}. Check the local API and token.`);
    return response.json();
  }
}
