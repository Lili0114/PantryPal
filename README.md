# PantryPal

**A little less waste. A lot more possibility.**

A local-first kitchen manager built from the supplied [project blueprint](docs/Project_Blueprint.md): Angular 22, ASP.NET Core / .NET 10, Entity Framework Core, and PostgreSQL. This is a working **core MVP**, not a claim that every future roadmap feature has been implemented.

PantryPal runs entirely on your own machine. No hosted version is deployed, and no AI provider was called during development. Cloud AI is disabled by default. Package downloads are needed for installation; normal core application use needs no internet connection.

## Start here

**Windows:** follow the [Windows setup guide](docs/windows-setup.md). Docker Desktop installs and runs the application dependencies; do not run the Bash bootstrap/development scripts for Docker.

**macOS/Linux without Docker:** install Node.js 22.22.3+ within the 22.x release line (or 24.15.0+ within 24.x), npm, Bash, curl, tar, and PostgreSQL 18 binaries on your path. Start from the downloaded project folder:

```bash
cd /path/to/PantryPal
bash scripts/bootstrap.sh
bash scripts/dev.sh
```

Run `bootstrap.sh` on the first native setup, after deleting dependency/tool folders, or after dependency updates. On ordinary later launches, run only `dev.sh`. Native Windows/Git Bash is not a supported execution path; use Docker Desktop instead.

Open **http://127.0.0.1:4200**. Create your own local account. Passwords need at least 10 characters, an uppercase letter, a lowercase letter, and a number. No email is sent and no cloud account is created.

Your kitchen starts empty. Add groceries yourself, or explicitly choose **Explore a sample kitchen** on the dashboard. The sample is fictional and only available for an empty kitchen. There are no built-in production credentials.

`Ctrl+C` stops the web app and API. The isolated PostgreSQL instance keeps running; stop it with:

```bash
bash scripts/stop-database.sh
```

### Native dependency setup

PostgreSQL tools must include `initdb`, `pg_ctl`, `psql`, and `createdb`. A system .NET installation is not required. macOS already provides Bash, curl, and tar; Node.js/npm and PostgreSQL are separate installations.

The bootstrap script downloads a project-local .NET 10 SDK and dependencies. It does not install system packages, initialize Git, or configure a remote. A project-local npm 11 invocation avoids a peer-resolution bug in npm 10.9.8. Angular analytics and .NET telemetry are disabled.

| Local service | Address |
| --- | --- |
| Angular app | `http://127.0.0.1:4200` |
| ASP.NET API | `http://127.0.0.1:5050` |
| PostgreSQL | `127.0.0.1:5433` |
| Health check | `http://127.0.0.1:5050/health` |
| OpenAPI document | `http://127.0.0.1:5050/api/openapi/v1.json` |

Use the same browser hostname consistently. `localhost` and `127.0.0.1` have separate cookies.

## What's implemented

- Responsive cream-and-green interface: dashboard, pantry, recipes, meal planner, shopping lists, assistant, insights, and settings.
- ASP.NET Identity registration/login, HttpOnly sessions, anti-CSRF protection, account lockouts, request limits, user isolation, and revocable read-only API tokens.
- Per-user ingredient catalogue, aliases, custom storage locations, editable preferences, timezone-aware expiration warnings, and separate purchase batches.
- Pantry CRUD, optimistic edit conflicts, consumption, discards, soft deletion, and an immutable inventory audit history.
- Transactional first-expired-first-out (FEFO) consumption, compatible-unit conversion, shortage rejection, and concurrent-write protection.
- Recipe CRUD, favorites, serving scaling, deterministic availability/missing quantities, and explainable ranking.
- Weekly meal planning and shopping-list generation that aggregates all meal requirements before subtracting pantry stock once.
- Multiple shopping lists, free-text/catalogue items, edit/check/remove, and confirmed purchase-to-pantry with duplicate protection.
- Real consumption/discard insights, never fabricated cost, nutrition, or environmental statistics.
- Optional OpenAI and Gemini adapters, bounded read-only tool calling, conversation history, and validated structured recipe drafts that must be reviewed and saved manually.
- A separate read-only TypeScript MCP server using the official SDK and authenticated backend API.
- Initial EF migration, local database scripts, Docker Compose, xUnit/Vitest/Playwright tests, architecture diagrams, decisions, and a local acceptance-criteria backlog.

### Explicitly not implemented yet

Receipt/fridge image extraction, barcode/Open Food Facts lookup, scheduled notifications, AI-generated meal-plan workflows, writable MCP tools, vector retrieval, nutritional data, cost analytics, mobile apps, and cloud deployment are future work. The Scan page states this plainly and provides manual entry rather than a nonfunctional upload control. No external integration is secretly enabled.

Checks run locally with `scripts/test.sh`. There is no CI pipeline (`.github` workflows) or publish command yet.

## Screenshots

The screenshots are captured by browser tests using fictional data:

![PantryPal desktop dashboard](docs/screenshots/dashboard-desktop.png)

[Mobile dashboard](docs/screenshots/dashboard-mobile.png)

## Architecture

```mermaid
flowchart LR
    Browser[Angular 22 / Signals / Reactive Forms] -->|same-origin API + HttpOnly cookie + CSRF| API[ASP.NET Core API]
    MCP[Optional TypeScript MCP / stdio] -->|read-only bearer token| API
    API --> App[Application use cases]
    App --> Domain[Domain rules / decimal quantities / FEFO]
    App --> Infra[EF Core / Identity / provider adapters]
    Infra --> PG[(Local PostgreSQL)]
    Infra -. disabled unless explicitly enabled .-> AI[OpenAI or Gemini]
```

The backend, not the browser or a model, owns inventory calculations and data access. The Domain project has no framework dependencies. Application uses EF Core query abstractions through `IKitchenDatabase`; Npgsql, persistence, Identity, and HTTP provider implementations live in Infrastructure. Web and MCP use the same application services.

```text
backend/
  PantryPal.Domain/          Entities, units, expiration, matching, FEFO
  PantryPal.Application/     Use cases, validation, AI abstraction/orchestration
  PantryPal.Infrastructure/  EF model/migrations, sample data, provider adapters
  PantryPal.API/             Auth, CSRF, rate limiting, REST/OpenAPI, error handling
  PantryPal.Tests/           Unit and real-PostgreSQL API integration tests
frontend/pantrypal-web/      Angular standalone, lazy routes, Signals, SCSS
mcp-server/                 Read-only stdio server and tests
infrastructure/docker/      Container images and same-origin nginx proxy
scripts/                    Local installation, running, database and checks
docs/                       Blueprint, diagrams, decisions, API guide, backlog
.local/                     Ignored database, keys, logs, test data
.tools/                     Ignored project-local .NET SDK/tooling
.cache/                     Ignored dependency and browser caches
```

## Domain policies

- Expiration dates are calendar dates in the user's configured kitchen timezone. “Expired” means before today. Today through `today + warningDays` is “ExpiringSoon”, inclusive.
- Expired and deleted batches never satisfy recipes or consumption. Unknown-date batches are usable but consumed after dated batches. Unknown is never represented as fresh.
- Quantities use C# `decimal` and PostgreSQL `numeric(28,12)`. UI-entered quantities accept up to six decimal places. Display rounding does not change stored quantities.
- Metric mass/volume conversions are supported, as are pieces/packages separately. A teaspoon is 5 ml, tablespoon 15 ml, and cup 240 ml. No mass-to-volume conversion or package-size assumption is made.
- All user writes run inside a transaction with a per-user PostgreSQL advisory lock. Batch edits also require the current version. Consumption updates and corresponding history commit together.
- Recipe duplicate ingredient lines aggregate by canonical ingredient and compatible unit dimension. Optional ingredients do not count toward completeness. Distinct ingredient IDs never auto-substitute.
- Shopping generation subtracts inventory once from aggregated requirements. Missing amounts round up to six decimal places so a positive shortage never becomes a zero-quantity item. It excludes optional ingredients, but does not reserve stock or subtract existing shopping-list entries. Regenerating intentionally creates another list; it does not overwrite one.
- Checking a shopping item does not alter inventory. Purchase confirmation can create a single new batch; repeats do not duplicate it.
- Deleting a batch retains its history. Ingredient/location deletion is rejected while existing or historical records reference it.
- Low stock is a configurable threshold per compatible base-unit group. It is not a demand forecast and is not ingredient-specific yet.

## Optional AI: explicit opt-in only

Keep the defaults for a fully local kitchen. To enable a cloud provider later, set these **backend environment variables** before starting:

```bash
export AI__Provider=OpenAI  # or Gemini
export AI__Model='your-supported-model-id'
export AI__ApiKey='your-private-provider-key'
bash scripts/dev.sh
```

Model IDs are deliberately not hard-coded: availability and permissions differ by provider/account. Use a model that supports function calling and structured JSON output. OpenAI uses the Responses API with `store: false`; Gemini uses `generateContent`. API access and billing are separate from consumer chat subscriptions.

**Enabling AI sends prompts, recent conversation, and requested kitchen data to that provider.** It does not make the provider local. Review the provider's retention policy. `store: false` is not a universal no-retention guarantee. Never put a provider key in Angular, Git, screenshots, or MCP tool output.

The assistant has only allowlisted read tools and a five-round/eight-call/60-second budget. It cannot mutate inventory. Recipe generation returns a schema-validated, unsaved draft that must pass ordinary API validation on manual save. Core features work with the provider off or unavailable.

Adapters are tested with fake HTTP responses. Live provider calls have intentionally **not** been made or billed. Vision/upload support is deferred rather than accepting unsafe or unreviewed uploads.

## Optional MCP

```bash
cd mcp-server
npm run build
PANTRYPAL_API_URL=http://127.0.0.1:5050 PANTRYPAL_TOKEN='token-from-settings' npm start
```

MCP speaks **stdio**, not public HTTP. Configure an external client to launch `node /absolute/path/to/PantryPal/mcp-server/dist/server.js` with the two environment variables. Only loopback API origins are accepted. Tokens are SHA-256-hashed in PostgreSQL, read-only, expire after 30 days, and can be revoked immediately in Settings. All mutating API calls using these tokens are rejected independently of the client's intent.

Available tools: `pantry_get_inventory`, `pantry_get_expiring`, `pantry_search_recipes`, `pantry_get_meal_plan`, `pantry_get_shopping_lists`; plus a preferences resource and food-waste prompt. No write tools are exposed until a server-bound human-confirmation mechanism exists.

**Connecting a cloud AI client can disclose returned tool data to that client's provider.** Nothing automatically registers this MCP server with any client.

## Tests and local checks

```bash
bash scripts/test.sh
```

This runs backend unit/API integration tests against a separate `pantrypal_tests` PostgreSQL database, Angular unit tests and production build, and MCP tests/build. Integration tests enforce a database name ending in `_tests`; they never reset your main kitchen. Without `PANTRYPAL_TEST_CONNECTION`, those integration tests are explicitly skipped, not reported as passing.

For browser tests, run a development app backed by a **separate test database**, then:

```bash
source scripts/env.sh
export PANTRYPAL_TEST_ALLOW_WRITES=1
cd frontend/pantrypal-web
npx playwright install chromium
npm run build
npm run e2e
```

Playwright covers both desktop and a mobile viewport: registration, sample data, consumption, missing-ingredient shopping lists, shopping checkboxes, meal planning, offline assistant behavior, persisted settings, and horizontal-overflow checks. Tests create fictional local accounts. Do not point them at a database holding important personal data.

See [testing and verification](docs/testing.md) for exact setup and checks.

## Docker alternative

No Docker images have been published. To build and run locally:

```bash
test -f .env || cp .env.example .env
docker compose up --build --wait --wait-timeout 120
```

The web app and API bind only to host loopback. PostgreSQL is available only inside the Compose network and uses a persistent named Docker volume. Do not run native and Docker modes on the same ports at once. `.env` is used by Compose; the native scripts use shell environment variables instead.

Docker installs the application dependencies during the build. Do not run `scripts/bootstrap.sh` or `scripts/dev.sh` for this workflow. On Windows, use PowerShell with Docker Desktop running Linux containers; use `Copy-Item .env.example .env` instead of `cp`, and only copy it if `.env` does not already exist.

Production builds disable critical-CSS inlining in `frontend/pantrypal-web/angular.json`: Angular's inline stylesheet activation script is blocked by the web server's `script-src 'self'` policy. CSS is loaded through a regular stylesheet link instead, keeping the security policy intact. If an older Docker build shows an unstyled page, copy the updated `angular.json` to that machine and rebuild just the web container from the project root:

```powershell
docker compose up -d --build --no-deps web
```

Then refresh the browser with `Ctrl+F5`. This does not reset the database or require Bootstrap CSS.

`docker compose down` stops containers while retaining data. Adding `--volumes` **destroys the Docker database and session keys**; do not do that unless you intentionally want to erase them.

This configuration uses local-development HTTP and credentials. Before any non-loopback deployment, add HTTPS, production cookie settings, secrets management, backups, provider budgeting, and a proper security review. Public deployment is outside this delivery.

## Data and troubleshooting

- Native data: `.local/postgres`; logs: `.local/api.log`, `.local/postgres.log`; session-protection keys: `.local/keys`.
- The local PostgreSQL credentials are deliberately development-only: `pantrypal` / `local-development-only`. The listener is `127.0.0.1:5433`, separate from a system database on 5432.
- If a port is occupied, stop the conflicting instance. The scripts do not kill unrelated services or reuse a system PostgreSQL database.
- If the web app says the API is unavailable, check `.local/api.log` and `/health`.
- If anti-CSRF validation fails after restarting or switching accounts, reload the page. Do not disable CSRF checks.
- Changing a batch in two browser windows produces a conflict; reload before reapplying the edit.
- Back up the local database with `pg_dump` while it is running. Treat backups, cookies, session keys, and API tokens as private. Deleting `.local` deletes your kitchen and sessions.
- No license has been chosen yet, so all rights are reserved by default. Add a `LICENSE` file before others reuse or distribute the code.

## Further documentation

- [Windows installation and troubleshooting](docs/windows-setup.md)
- [v1 release checklist and limitations](docs/release-v1.md)
- [System overview](docs/architecture/system-overview.md)
- [Database design and ER diagram](docs/architecture/database-design.md)
- [AI architecture and privacy](docs/architecture/ai-architecture.md)
- [REST API guide](docs/api/README.md)
- [Prioritized local backlog](docs/backlog.md)
- [Architecture decisions](docs/decisions/ADR-001-modular-monolith.md)
