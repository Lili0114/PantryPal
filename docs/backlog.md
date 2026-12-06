# Prioritized local backlog

This is a local substitute for hosted GitHub Issues. Nothing here has been published. The original blueprint describes staged delivery; this release completes the core kitchen loop and adds optional provider/MCP foundations without pretending the entire long-term roadmap is finished.

## Delivered foundation and core MVP

- Angular standalone/lazy-route application, responsive layout, Signals, forms, local artwork.
- .NET 10 four-project backend, OpenAPI, health, structured logs, PostgreSQL/EF migration.
- Local registration/authentication, anti-CSRF, ownership, preferences, catalogue and locations.
- Separate inventory batches, all-time history, deterministic expiration, FEFO, shortage/concurrency checks.
- Recipes/favorites, matching, serving scaling, missing quantities, shopping lists and confirmed purchase import.
- Weekly saved-recipe meal planning and aggregate meal-plan shopping generation.
- Local insights from actual inventory events.
- Optional provider abstraction, OpenAI/Gemini HTTP adapters, bounded read-only chat tools, validated unsaved recipe proposals.
- Read-only stdio MCP, scoped/hashed/revocable tokens, no automatic client setup.
- Local tests/build scripts, Docker configuration, diagrams, decisions and reproducible screenshots.

## P0 — Before enabling cloud AI for real data

1. **Live provider acceptance matrix.** With explicit consent and test credentials, validate a supported model's tool continuation, structured output, refusals, rate limits and cancellations against each provider. Record provider/model/date, without retaining credentials or sensitive prompts.
2. **Output evaluation.** Run the 30 cases in `docs/ai-evaluation.md` and inspect invented inventory, forbidden writes and incorrect availability claims. Define pass thresholds before expanding tools.
3. **Provider budgets.** Persist usage/latency metadata, establish per-user daily token/cost ceilings, and make cancellation visible. No automatic failover that silently discloses data to another provider.

## P1 — Core usability and robustness

4. **Ingredient-specific low-stock thresholds.** Store threshold plus unit per ingredient; convert compatible units and show a low-stock dashboard list. Do not compare grams with pieces.
5. **Richer catalogue/recipe search.** Server-side paging, categories, preparation-time filters, normalized alias lookup, ingredient filters and debounced input. Alias search must not become automatic substitution.
6. **Dashboard refinement.** Recently-added widget, richer upcoming-week summary and configurable attention cards. Use server-derived state only.
7. **Plan management.** Multiple named plans per week, a date-range query API, edit-conflict protection for plans/lists, and clone-week flow. Current UI manages one visible plan per week while API supports date-range plan records.
8. **Account lifecycle.** Password change/reset with a local recovery policy, account deletion/export, explicit session invalidation, and user-visible backup/restore. Do not invent an email delivery service.
9. **Accessibility audit.** Full keyboard/screen-reader testing, contrast refinements, automated axe checks, and localization. Current dialogs are focus-trapped and pages tested at desktop/mobile sizes.
10. **Unit precision policy.** Add rational or base-unit storage for extreme repeated conversions between cups and millilitres if sub-micro-unit accuracy becomes important. Keep cooking display rounding separate from persisted stock.

## P2 — Confirmed AI planning and assisted entry

11. **AI meal-plan drafts.** Strict schema referencing owned recipe IDs, allowed dates/types/servings, backend missing-quantity calculation, editable review, then one user-confirmed atomic save.
12. **Server-bound write proposals.** Signed/opaque proposal ID, owner, expiry, immutable payload hash, current inventory version, single-use execution and a cookie-only confirmation endpoint. Neither provider nor MCP token can self-confirm.
13. **Receipt extraction.** Validate maximum file size and magic bytes; allow only selected image types; strip metadata; private temporary storage; explicit provider transfer consent; schema validation; uncertainty markers; correctable ingredient linking; human confirmation; cleanup and audit. Never accept inferred expiration dates as certain.
14. **Fridge recognition.** Reuse secure upload/review boundaries, expose uncertainty, and never equate visible counts with reliable inventory. No automatic overwrite.
15. **Barcode lookup.** Explicitly opt-in Open Food Facts request with documented User-Agent, timeout/caching, manual fallback and review of quantity/expiration. Lookup must not directly add a batch.

## P3 — After a reliable MVP

16. Scheduled expiration reminders with timezone handling and deduplicated delivery; email/push adapters only after explicit configuration.
17. Provider-aware private file storage and expiring access URLs; no public receipt buckets.
18. Scoped MCP write proposals using the P2 confirmation boundary; tests proving cloud clients cannot bypass approval.
19. Recipe-document retrieval and optional pgvector only when an actual unstructured corpus justifies it.
20. Validated receipt spending insights and product nutrition sources, with limitations clearly stated.
21. Android client after the responsive web workflows are validated with real users.
22. Public hosting/CI/CD only if separately requested, after HTTPS, production secrets, durable backups, policy review and a chosen license. No publishing task is authorized by this local delivery.
