# Testing and verification

## Verified locally on 2026-12-06

| Check | Result |
| --- | --- |
| .NET domain/provider unit tests and real-PostgreSQL API integration tests | 47 passed, 0 skipped |
| Angular unit tests | 11 passed |
| MCP unit tests | 6 passed |
| Playwright desktop/mobile kitchen and empty-kitchen journeys against Docker | 4 passed |
| Production stylesheet/CSP regressions, desktop/mobile | 2 passed |
| Authenticated MCP SDK stdio handshake, tools, resource, prompt | Passed |
| Angular production build and MCP TypeScript build | Passed |
| Shell syntax and Docker Compose configuration validation | Passed |
| Linux/arm64 Docker image builds, migrations, stack readiness | Passed |
| Docker database dump/restore and container recreation persistence | Passed |
| npm advisory audit, including development dependencies | 0 reported vulnerabilities after Zod update |
| API direct/transitive NuGet advisory audit | 0 reported vulnerabilities |

The 70 tests include manual catalogue/batch entry, recipe creation/editing/favorites, logout/login, malformed-input validation, tiny shopping shortages, user isolation, and the complete sample-kitchen flow. Docker was exercised on an Apple Silicon Mac using Linux/arm64 containers, not on Windows. Test data stays in separate native/Compose databases. Live cloud AI calls were not executed.

## All non-browser checks

Run `bash scripts/test.sh` from the project root. The script starts only this project's PostgreSQL cluster, creates a separate `pantrypal_tests` database if absent, and runs .NET, Angular and MCP tests/builds. It does not drop databases. Test accounts are fictional and use unique addresses.

Backend unit tests cover expiration boundaries, unit compatibility, FEFO ordering, unknown/expired/deleted stock, non-mutating shortage rejection, scaling, optional/duplicate ingredients, canonical identity, aggregation and ranking. Provider HTTP fixtures cover tool round trips, Gemini thought-signature preservation, disabled mode, provider errors and iteration limits.

API integration tests use `WebApplicationFactory` with real PostgreSQL migrations and check unauthenticated access, CSRF, cross-user references, concurrent consumption, stale edit versions, retained audit history, idempotent purchase import, read-only tokens/revocation and AI-off core use. The test connection string must name a database ending in `_tests`.

Angular tests exercise calendar-day formatting and safe error feedback; production compilation enforces strict templates/types. MCP tests cover loopback-only configuration, token requirements, authenticated reads, redirect refusal and safe errors.

With an isolated test API running and `PANTRYPAL_TEST_ALLOW_WRITES=1`, `node scripts/verify-mcp.mjs` additionally exercises a real stdio SDK handshake, tool discovery, authenticated inventory retrieval, a resource and prompt discovery. It creates a fictional test account and revokes its temporary token afterward. Do not run it against a personal-data database. The opt-in flag acknowledges test writes; it does not itself guarantee that the target database is isolated.

## Desktop/mobile browser tests

Do not run tests against a kitchen containing real personal data. Use a separate database:

```bash
cd /path/to/PantryPal
source scripts/env.sh
bash scripts/database.sh
PGPASSWORD=local-development-only createdb -h 127.0.0.1 -p 5433 -U pantrypal pantrypal_e2e_tests
export ConnectionStrings__Kitchen='Host=127.0.0.1;Port=5433;Database=pantrypal_e2e_tests;Username=pantrypal;Password=local-development-only'
bash scripts/dev.sh
```

If the dedicated database already exists, skip `createdb`. In a second terminal:

```bash
cd /path/to/PantryPal
source scripts/env.sh
export PANTRYPAL_TEST_ALLOW_WRITES=1
cd frontend/pantrypal-web
npx playwright install chromium
npm run build
npm run e2e
```

Chromium is stored under the project-local `.cache/playwright`. The tests create new fictional users, capture desktop/mobile screenshots, and check core user journeys and browser errors. Browser traces and screenshots are stored in ignored test-result directories; ordinary test runs do not overwrite the documentation screenshots.

After testing, stop that app, unset `ConnectionStrings__Kitchen`, then launch `scripts/dev.sh` normally to return to the untouched primary `pantrypal` database.

## Production styling regression

The production styling test loads the compiled frontend with the exact Content Security Policy from `infrastructure/docker/nginx.conf`. Playwright intercepts all network requests and supplies local build files and unauthenticated API fixtures; no backend, database, or running container is needed. Both desktop and mobile checks verify the layout, button styling, active stylesheet, absence of horizontal overflow, and absence of CSP console errors.

Verified locally on 2026-12-06: both viewport checks reproduced the missing styles in the old production build and passed after disabling critical-CSS inlining. The updated Angular production build and actual Docker browser journeys also passed. Windows execution remains unverified.

With frontend dependencies and the Playwright Chromium browser installed, run from `frontend/pantrypal-web`:

```bash
npm run build
npm run e2e -- production-styles.spec.ts
```

If using the project-local browser cache, first source `scripts/env.sh` from the project root. This regression catches critical-CSS inlining that leaves the stylesheet in print-only mode when the inline activation script is blocked. It does not replace a full Docker or Windows smoke test.

## Isolated Docker release checks

Requires Docker Compose 2.24.4+ for the test override syntax. From the project root:

```bash
docker compose -p pantrypal-release-check -f docker-compose.yml -f docker-compose.test.yml up --build --wait --wait-timeout 120
```

This uses different ports (web `14200`, API `15050`), a separate Compose project/volumes, the database `pantrypal_release_tests`, and disabled AI. Always include the explicit project name and both files so test accounts never land in your normal stack. Test volumes contain only fictional data, but are retained on ordinary shutdown.

For automated checks, install native Node/npm development dependencies and Playwright Chromium first; these are not required for ordinary Docker app use. From the project root on macOS/Linux:

```bash
source scripts/env.sh
export PANTRYPAL_TEST_ALLOW_WRITES=1
export PANTRYPAL_E2E_URL=http://127.0.0.1:14200
export PANTRYPAL_API_URL=http://127.0.0.1:15050
npm --prefix frontend/pantrypal-web run build
npm --prefix frontend/pantrypal-web run e2e
npm --prefix mcp-server run build
node scripts/verify-mcp.mjs
```

In PowerShell, set the same variables with `$env:PANTRYPAL_TEST_ALLOW_WRITES="1"`, `$env:PANTRYPAL_E2E_URL="http://127.0.0.1:14200"`, and `$env:PANTRYPAL_API_URL="http://127.0.0.1:15050"`; do not source Bash scripts. Install both projects with `npm ci --prefix <project-folder>` first and install Chromium from the frontend folder with `npx playwright install chromium`.

Stop the isolated stack with:

```bash
docker compose -p pantrypal-release-check -f docker-compose.yml -f docker-compose.test.yml down
```

## Dependency advisories

Rerun these before release; they need access to the public registry/advisory feeds. They send dependency metadata, not kitchen data:

```bash
npm audit --prefix frontend/pantrypal-web
npm audit --prefix mcp-server
dotnet list backend/PantryPal.API/PantryPal.API.csproj package --vulnerable --include-transitive
```

For native .NET, first source `scripts/env.sh` to use the project-local SDK. The audit found GHSA-mrhx-c7xc-m3w5 in Zod 3; the MCP manifest requires at least patched Zod 4.6.6 and the lockfile resolves 4.6.7. Both complete npm audits and the API NuGet audit returned no vulnerabilities after the fix. The host's npm DNS lookup failed during this audit, so the successful advisory checks ran in disposable local containers.

## Manual acceptance

1. Register an empty kitchen and optionally seed explicit fictional data.
2. Add the same ingredient in two batches with different dates; consume across them and inspect history.
3. Open two tabs, edit the same batch in both; ensure the second stale save produces a conflict.
4. Create a recipe with two lines of the same canonical ingredient; verify aggregate missing quantities.
5. Add two meals using the same ingredient; ensure weekly shopping subtracts pantry only once.
6. Purchase a catalogue-linked shopping item twice; confirm exactly one pantry batch exists.
7. Check non-AI workflows with providers disabled. Do not supply a key unless external data transfer is explicitly desired.
8. At phone width, navigate with the menu, open/close dialogs using keyboard, and verify no horizontal overflow.

## Verification limits

Live OpenAI/Gemini calls are not part of default tests and have not been made. Native tests and Linux/arm64 Docker builds/runtime were verified on macOS. Windows/WSL2, Linux/amd64, full accessibility, and public deployment have not been verified. No public deployment or hosted CI run is implied. See [release readiness](release-v1.md) before tagging a version.
