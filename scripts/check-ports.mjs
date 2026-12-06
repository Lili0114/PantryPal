import { createServer } from 'node:net';

for (const port of [4200, 5050]) {
  await new Promise((resolve, reject) => {
    const server = createServer();
    server.once('error', () => reject(new Error(`Local port ${port} is already in use or unavailable. Stop the other app before starting PantryPal.`)));
    server.listen(port, '127.0.0.1', () => server.close(resolve));
  });
}
