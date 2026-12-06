import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';
import { StdioServerTransport } from '@modelcontextprotocol/sdk/server/stdio.js';
import { z } from 'zod';
import { KitchenClient } from './client.js';

const client = new KitchenClient({ baseUrl: process.env['PANTRYPAL_API_URL'] ?? 'http://127.0.0.1:5050', token: process.env['PANTRYPAL_TOKEN'] ?? '' });
const server = new McpServer({ name: 'pantrypal-local', version: '1.0.0' });
const annotations = { readOnlyHint: true, destructiveHint: false, idempotentHint: true, openWorldHint: false };
const result = async (path: string) => {
  try { return { content: [{ type: 'text' as const, text: JSON.stringify(await client.get(path)) }] }; }
  catch (error) { return { isError: true, content: [{ type: 'text' as const, text: error instanceof Error ? error.message : 'Local API request failed.' }] }; }
};

server.registerTool('pantry_get_inventory', {
  description: 'Read the authenticated user’s actual inventory. Results are paginated; inspect total and request additional pages. Never assume ownership of unlisted ingredients.',
  inputSchema: { query: z.string().max(120).optional(), page: z.number().int().min(1).max(10000).default(1), pageSize: z.number().int().min(1).max(200).default(100) }, annotations
}, ({ query, page, pageSize }) => result(`/api/pantry/items?${new URLSearchParams({ query: query ?? '', page: String(page), pageSize: String(pageSize) })}`));
server.registerTool('pantry_get_expiring', {
  description: 'Read expiring and expired batches, with deterministic status labels. Never recommend consuming expired food.',
  inputSchema: { daysAhead: z.number().int().min(0).max(365).default(3) }, annotations
}, ({ daysAhead }) => result(`/api/pantry/expiring?daysAhead=${daysAhead}`));
server.registerTool('pantry_search_recipes', {
  description: 'Read saved recipes ranked by backend inventory matching, expiration urgency, time, and favorites.',
  inputSchema: { maxTime: z.number().int().min(1).max(1440).optional(), servings: z.number().int().min(1).max(100).optional() }, annotations
}, ({ maxTime, servings }) => {
  const query = new URLSearchParams();
  if (maxTime) query.set('maxTime', String(maxTime));
  if (servings) query.set('servings', String(servings));
  return result(`/api/recipes/matches?${query}`);
});
server.registerTool('pantry_get_meal_plan', { description: 'Read the current user’s saved meal plans. No plans are modified.', inputSchema: {}, annotations }, () => result('/api/meal-plans'));
server.registerTool('pantry_get_shopping_lists', { description: 'Read current shopping lists and their checked status.', inputSchema: {}, annotations }, () => result('/api/shopping-lists'));
server.registerResource('preferences', 'pantrypal://preferences', { description: 'Kitchen preferences for this authenticated user', mimeType: 'application/json' }, async uri => ({ contents: [{ uri: uri.href, mimeType: 'application/json', text: JSON.stringify(await client.get('/api/users/preferences')) }] }));
server.registerPrompt('reduce-food-waste', { description: 'Plan a meal around ingredients that should be used soon.' }, () => ({ messages: [{ role: 'user', content: { type: 'text', text: 'Check pantry_get_expiring and pantry_search_recipes. Suggest a saved recipe using soon-to-expire, non-expired ingredients. Use backend missing quantities, never invent stock, and clearly explain that nothing has been saved or consumed.' } }] }));

await server.connect(new StdioServerTransport());
