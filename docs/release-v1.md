# v1 release readiness

Audit date: **2026-12-06**. Scope: **local-first core MVP**, with optional, explicitly enabled AI/MCP integrations. This is not completion of every feature in the original blueprint or approval for public internet hosting.

## Verdict

The local release checks pass. The project is a **v1 release candidate**; finish the Windows smoke test and publication/ownership decisions below before tagging a public `v1.0.0`. Nothing was committed, pushed, deployed, or published during this audit.

## Verified

- 47 backend unit/provider/API integration tests, no skips; 11 Angular unit tests; 6 MCP unit tests; 6 desktop/mobile browser tests: **70 passed**.
- Angular production and MCP TypeScript builds; fresh Linux/arm64 Docker image builds; PostgreSQL migrations; nginx-to-API readiness.
- Real desktop/mobile kitchen journeys through Docker, plus production CSS checked under the actual configured Content Security Policy. The missing-style bug is fixed without relaxing `script-src`.
- MCP stdio handshake, tool discovery, authenticated reads, preferences resource, prompt discovery, and temporary-token revocation after upgrading Zod.
- Database dump/restore into a different test database. User, pantry, recipe, shopping-list, and inventory-history counts match. Container recreation with retained volumes preserves these counts.
- Current npm audits for both projects, including dev dependencies: no reported vulnerabilities after updating Zod (locked to 4.6.7, with a minimum of 4.6.6). API direct/transitive NuGet audit: no reported vulnerabilities. These are point-in-time advisory checks, not a guarantee against undiscovered flaws.
- Publishable source inventory inspected: no matching private-key/API-token patterns or machine-specific home paths found. Runtime data, credentials, backups, dependency caches, and generated outputs are excluded by ignore rules. Staged changes still require human review before any actual commit.

## Fixes made during the audit

- Reject null recipe/meal-plan entries with validation errors instead of HTTP 500; reject null ingredients in AI drafts.
- Round generated shortages **up** to six decimal places so valid, tiny scaled recipes do not produce zero-quantity shopping rows or insufficient purchases.
- Upgrade vulnerable MCP Zod 3 to patched Zod 4 and retest its SDK integration.
- Preserve Docker security policy while fixing production CSS loading.
- Add a Docker web/API/database readiness check and an isolated Compose test configuration.
- Require an explicit test-write opt-in for browser journeys and MCP verification; keep screenshots in ignored test artifacts.
- Clarify Docker versus native bootstrap instructions, detect unsupported native Node/OS setups, and pin the native npm bootstrap helper version.
- Strengthen secret/backup ignore rules, enforce LF for shell scripts on future Git checkouts, and remove personal paths from setup documentation.

## Before tagging v1.0.0

- [ ] **Windows smoke test:** follow [Windows setup](windows-setup.md) from a fresh source copy. Confirm a fully styled page, registration/login, add/consume groceries, save a recipe/plan/list, restart Docker, and verify the data remains. Docker is verified on a Mac with Linux/arm64 containers; Windows/WSL2 and Linux/amd64 have not been directly tested.
- [ ] **Distribution rights/license:** confirm you may publish the blueprint, code, screenshots, and other assets. Choose a license or explicitly keep the repository private/proprietary. No license was selected on your behalf; do not describe this as licensed open source until you choose one.
- [ ] **Private-data review:** inspect every staged file before your first commit. Never include `.env` variants, `.local`, `.cache`, `.tools`, backups, logs, tokens, real-user screenshots, private registry configuration, or `node_modules`. Keep `.env.example` and both lockfiles. Ignore rules do not remove files that have already been tracked.
- [ ] **Rerun checks after changes:** follow [testing](testing.md), rerun npm/NuGet advisory checks, and resolve new high/critical findings or document a specific reviewed exception. Keep the release test results with the release notes.
- [ ] **Scope/release notes:** retain the limitations below and the [changelog](../CHANGELOG.md). Only tag `v1.0.0` after you accept those limits and complete the checks; the existing package versions alone are not a release approval.

## Intentional v1 limits

- Local development HTTP, loopback bindings, and documented development-only database credentials. **Not suitable for internet-facing production deployment** without HTTPS, hardened secrets/session settings, rate-limit/abuse review, backups, monitoring, and a separate deployment review.
- No password recovery/change UI, account deletion/export workflow, or automated backups yet. Keep private backups, remember your account password, and avoid depending on this as the only copy of irreplaceable data.
- Receipt/fridge scanning, barcode integration, notifications, AI meal-plan generation, writable MCP, vector search, mobile apps, nutrition, and spending analytics are deferred. The UI/backlog explicitly identify unavailable features.
- Cloud AI is disabled. Provider adapters use fake HTTP fixtures; live model acceptance, cost limits, and the AI evaluation matrix remain prerequisites before enabling AI for real kitchen data.
- Full screen-reader/accessibility review, scale/load testing, and concurrent edit conflict protection outside pantry batches are future work. Current tests cover responsive layouts and core user journeys, not every browser or assistive technology.

## Source transfer

Share the source/configuration/docs only, or use Git ignore rules when you later initialize a repository. Reinstall native dependencies with `bootstrap.sh`; Docker users rebuild the images instead. Never copy raw macOS PostgreSQL files into Windows. Use a private database dump/restore if moving existing data.

The audit installed dependencies temporarily and used an isolated `pantrypal-release-check` Compose project. Its containers can be stopped without deleting volumes; it does not use the normal `pantrypal` database. Nothing in this document authorizes automatic publishing.
