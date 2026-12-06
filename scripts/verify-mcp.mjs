import { Client } from '../mcp-server/node_modules/@modelcontextprotocol/sdk/dist/esm/client/index.js';
import { StdioClientTransport } from '../mcp-server/node_modules/@modelcontextprotocol/sdk/dist/esm/client/stdio.js';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';

const base = process.env.PANTRYPAL_API_URL ?? 'http://127.0.0.1:5050';
if (process.env.PANTRYPAL_TEST_ALLOW_WRITES !== '1') throw new Error('Use an isolated test database and set PANTRYPAL_TEST_ALLOW_WRITES=1. See docs/testing.md.');
if (!['localhost', '127.0.0.1'].includes(new URL(base).hostname)) throw new Error('Only loopback verification is allowed.');
const cookies = new Map();
let csrf = '';
async function request(path, body, method = body === undefined ? 'GET' : 'POST') {
  const response = await fetch(`${base}/api${path}`, {
    method,
    headers: { Cookie: [...cookies].map(([name, value]) => `${name}=${value}`).join('; '), 'Content-Type': 'application/json', 'X-XSRF-TOKEN': csrf },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  for (const header of response.headers.getSetCookie()) {
    const cookie = header.split(';')[0];
    const separator = cookie.indexOf('=');
    cookies.set(cookie.slice(0, separator), cookie.slice(separator + 1));
  }
  csrf = decodeURIComponent(cookies.get('XSRF-TOKEN') ?? '');
  assert.ok(response.ok, `${path}: ${response.status} ${await response.clone().text()}`);
  return response.status === 204 ? null : response.json();
}

await request('/auth/csrf');
await request('/auth/register', { email: `mcp-test-${Date.now()}@example.test`, password: 'KitchenTest123!', displayName: 'MCP test' });
await request('/auth/csrf');
await request('/users/sample-data', {});
const { token, id: tokenId } = await request('/auth/tokens', { name: 'Temporary test token' });
const transport = new StdioClientTransport({
  command: process.execPath,
  args: [fileURLToPath(new URL('../mcp-server/dist/server.js', import.meta.url))],
  env: { PANTRYPAL_API_URL: base, PANTRYPAL_TOKEN: token },
  stderr: 'pipe'
});
const client = new Client({ name: 'pantrypal-local-verification', version: '1.0.0' });
try {
  await client.connect(transport);
  const { tools } = await client.listTools();
  assert.equal(tools.length, 5);
  assert.ok(tools.every(tool => tool.annotations?.readOnlyHint));
  const inventory = await client.callTool({ name: 'pantry_get_inventory', arguments: { page: 1, pageSize: 100 } });
  assert.equal(inventory.isError, undefined);
  assert.equal(JSON.parse(inventory.content[0].text).total, 12);
  const { contents } = await client.readResource({ uri: 'pantrypal://preferences' });
  assert.equal(JSON.parse(contents[0].text).warningDays, 3);
  const { prompts } = await client.listPrompts();
  assert.equal(prompts.length, 1);
  console.log('MCP stdio handshake, five read tools, authenticated inventory, preferences resource, and prompt discovery passed.');
} finally {
  await client.close();
  await request(`/auth/tokens/${tokenId}`, undefined, 'DELETE');
}
