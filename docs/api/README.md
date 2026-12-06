# Local REST API

Base URL: `http://127.0.0.1:5050`. OpenAPI: `/api/openapi/v1.json`. Health: `/health` (503 when the database is unavailable).

## Sessions and CSRF

1. `GET /api/auth/csrf` stores the anti-forgery cookie and readable `XSRF-TOKEN` request token.
2. Send that request token as `X-XSRF-TOKEN` on **every** POST/PUT/DELETE, including registration and login, while retaining cookies.
3. `POST /api/auth/register`: `{email,password,displayName}`, or `/api/auth/login`: `{email,password}`.
4. Fetch `/api/auth/csrf` again after authentication changes. It is user-bound.
5. `/api/users/me` returns the current user. `/api/auth/refresh` refreshes the cookie; `/api/auth/logout` signs out.

Sessions are HttpOnly and SameSite Strict; local development uses HTTP-compatible cookies. Non-development environments require Secure cookies. There is no browser-localStorage access token. CORS is not enabled: Angular/nginx proxy the API on the same origin.

MCP uses `Authorization: Bearer <read-token>` instead of cookies. These tokens can only GET/HEAD. They cannot create more tokens or mutate data, even with an otherwise valid CSRF token.

## Endpoints

| Area | Methods / routes |
| --- | --- |
| Preferences | `GET, PUT /api/users/preferences` |
| Explicit fictional seed | `POST /api/users/sample-data` (empty kitchen only) |
| Tokens | `GET, POST /api/auth/tokens`; `DELETE /api/auth/tokens/{id}` |
| Catalogue | `GET, POST /api/ingredients`; `PUT, DELETE /api/ingredients/{id}` |
| Locations | `GET, POST /api/locations`; `PUT, DELETE /api/locations/{id}` |
| Inventory | `GET, POST /api/pantry/items`; `GET, PUT, DELETE /api/pantry/items/{id}` |
| Use stock | `POST /api/pantry/items/{id}/consume`; `POST /api/pantry/ingredients/{id}/consume` |
| Discard | `POST /api/pantry/items/{id}/discard` |
| Expiration/history | `GET /api/pantry/expiring?daysAhead=3`; `GET /api/pantry/transactions?page=1&pageSize=50` |
| Recipes | `GET, POST /api/recipes`; `GET, PUT, DELETE /api/recipes/{id}` |
| Recipe matching | `GET /api/recipes/matches`; `POST /api/recipes/match`; optional `servings`, `maxTime` query parameters |
| Favorites | `POST /api/recipes/{id}/favorite` (toggle) |
| Plans | `GET, POST /api/meal-plans`; `PUT, DELETE /api/meal-plans/{id}` |
| Shopping lists | `GET, POST /api/shopping-lists`; `DELETE /api/shopping-lists/{id}` |
| Shopping lines | `POST /api/shopping-lists/{id}/items`; `PUT, DELETE /api/shopping-lists/{id}/items/{itemId}` |
| Purchase | `POST /api/shopping-lists/{id}/items/{itemId}/purchase` |
| Generate list | `POST /api/shopping-lists/generate` |
| Dashboard/insights | `GET /api/dashboard`; `GET /api/insights` |
| AI config/chat | `GET /api/ai/settings`; `POST /api/ai/chat` |
| Recipe draft | `POST /api/recipes/generate` |
| Conversations | `GET /api/ai/conversations`; `GET, DELETE /api/ai/conversations/{id}` |

All routes except CSRF/authentication/health/OpenAPI require authentication. IDs are GUIDs. The server never accepts a client-selected owner. Missing and foreign-user objects both return 404.

## Important payloads

Pantry creation (`PUT` also requires the last returned `version`):

```json
{
  "ingredientId": "owned-ingredient-guid",
  "storageLocationId": "owned-location-guid",
  "quantity": 500,
  "unit": "g",
  "purchaseDate": "2026-12-01",
  "expirationDate": "2026-12-05",
  "notes": "Separate purchase batch"
}
```

Pantry filters: `query`, `category`, `location` (GUID), `status` (`Fresh`, `ExpiringSoon`, `Expired`, `Unknown`), `availableOnly`, `page`, `pageSize`. Page size is 1–200; page is 1–10,000. `availableOnly` means positive quantity, not necessarily unexpired; use status and respect returned expiration labels.

Consumption: `{ "quantity": 200, "unit": "g", "reason": "Dinner" }`. Even the batch-path endpoint consumes the **ingredient** using FEFO across its compatible, usable batches. Discard is batch-specific: `{ "quantity": 50, "reason": "Spoiled" }` in that batch's unit.

Generate a list: `{ "recipeId": "guid", "servings": 4, "name": "Dinner" }` **or** `{ "mealPlanId": "guid", "name": "This week" }`. Exactly one source is required. A complete pantry produces an intentionally empty list.

Purchase: `{ "addToPantry": true, "storageLocationId": "guid", "expirationDate": null }`. Requires a catalogue-linked item to add inventory. Repeating a previously added item does not create a duplicate batch.

Chat: `{ "message": "What can I cook?", "conversationId": null }`. AI disabled/unavailable returns 503 without affecting core use cases. Recipe generation: `{ "prompt": "A quick vegetarian dinner" }`, returning an unsaved recipe DTO.

## Errors

Use HTTP Problem Details: 400 validation/CSRF, 401 unauthenticated, 403 read-token mutation, 404 not found/not owned, 409 stale batch version, 429 rate limited, 503 provider/database unavailable, 504 request/provider timeout. Unexpected errors return a generic 500 while local server logs retain diagnostic context. No provider error body or API key is returned.
