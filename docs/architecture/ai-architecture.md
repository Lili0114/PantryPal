# AI architecture and privacy

## Two distinct integrations

PantryPal's own assistant uses `IAIProvider` and server-side tool callbacks. The separate MCP server exposes authenticated backend reads to external clients. Neither receives database credentials or executes model-generated SQL.

## Defaults

`AI:Provider=Disabled`. Core CRUD, FEFO, expiration, matching, ranking, scaling, meal planning, shopping generation and insights remain available. No provider calls occur just by opening the app. API keys and model names are backend-only environment configuration.

## Providers

- OpenAI: `POST https://api.openai.com/v1/responses`, function definitions with strict parameters, full output continuation including tool results, structured `text.format` JSON schema, and `store: false`.
- Gemini: `POST https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent`, function declarations, original returned content preserved (including thought signatures), function-response parts, and JSON-schema generation.
- Disabled provider: a safe 503 response with no outbound request.

No model IDs are invented or fixed in code. Choose an account-supported function-calling/structured-output model. Official API documentation was consulted during implementation; model availability and provider behavior still require an explicit live acceptance test with the user's credentials. HTTP fixture tests cover both adapters without transmitting data.

## Assistant tool boundary

Allowlisted tools have strict empty argument schemas: inventory, expiring items, recipe matches, meal plans, preferences. Backend identity and ownership are obtained from the authenticated request, never model arguments. Unknown tools and unexpected arguments are rejected. Responses are limited to 60,000 serialized characters and larger results return a structured size error, not truncated invalid JSON.

There are at most five provider rounds, eight tool calls, 2,000 output tokens per chat round and a 60-second end-to-end provider cancellation budget. Per-user AI requests are limited to ten per minute. The database operations currently use ordinary database command timeouts rather than inheriting the provider token at every query.

Returned text is rendered as text, not HTML. Names, receipt-like input, saved recipes and tool results are explicitly treated as untrusted data in system instructions. Security does not depend on instructions: no tool has write capability and only owner-filtered use cases are callable.

## Structured recipe proposals

1. The user chooses generation and sees the external-transfer notice.
2. Backend sends the prompt, current catalogue, first inventory page and preferences.
3. The provider is required to return a fixed JSON schema.
4. Backend validates required strings, ranges, ingredient ownership/identity, supported units and positive quantities.
5. The frontend opens an editable draft. Nothing has been saved.
6. Only ordinary, authenticated, anti-CSRF-protected recipe save persists the user's reviewed result.

Recipe availability is calculated by backend rules after saving, never accepted from a model. Generated cooking advice is not guaranteed safe for allergies or medical use.

## Retention and writes

Conversations are stored locally per user and can be deleted. Prompts and responses are not emitted into application logs. Upstream error bodies and keys are not surfaced. Deleting a local conversation does not erase provider-side retention. OpenAI `store: false` does not override all provider abuse-monitoring rules.

No AI inventory mutations, autonomous planning writes, receipt imports, or MCP writes exist in this version. Future write tools require a short-lived, user-bound proposal, a human-only confirmation endpoint, revalidation at commit time, and an idempotency key. A model-supplied `confirmed: true` flag is not sufficient consent.
