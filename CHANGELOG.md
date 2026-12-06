# Changelog

## 1.0.0 — Release candidate (not yet tagged or published)

### Core MVP

- Local accounts and private kitchens; cookie sessions, CSRF checks, owner isolation, and read-only revocable API tokens.
- Pantry batches, expiration tracking, FEFO consumption, immutable activity history, ingredients, and storage locations.
- Saved recipes and favorites, ingredient matching, serving scaling, weekly meal planning, shopping generation, and confirmed purchase-to-pantry.
- Responsive dashboard, settings, and activity-based insights.
- Optional read-only AI tools and reviewed recipe drafts; optional local stdio MCP server. Cloud AI stays disabled by default.

### Release hardening

- Fixed production CSS loading under Docker's Content Security Policy.
- Fixed malformed nested-input errors and tiny scaled shopping shortages.
- Updated MCP Zod to a patched 4.x release and verified SDK compatibility.
- Added Windows/Docker setup, readiness checks, isolated container testing, test-write safeguards, and safer source-transfer exclusions.
- Verified 70 tests, builds, Docker browser journeys, MCP integration, database backup/restore, and restart persistence.

See [release readiness](docs/release-v1.md) for remaining sign-off checks and explicit limitations. This release candidate does not include the complete blueprint roadmap or internet-facing deployment support.
