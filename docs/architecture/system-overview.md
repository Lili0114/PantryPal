# System overview

## Boundaries

PantryPal is a modular monolith, not a set of independently deployed microservices. Angular is a standalone web client. ASP.NET Core exposes authenticated use cases. PostgreSQL persists data. An optional stdio MCP adapter calls the same API with read-only credentials.

```mermaid
flowchart TB
    subgraph Local computer
        Web[Angular: lazy feature routes]
        Auth[Identity cookie + anti-CSRF]
        API[API: endpoints, error handling, rate limits]
        UseCases[KitchenService: owner-filtered use cases]
        Rules[Domain: decimal units / expiration / FEFO / matching]
        DB[EF Core + Npgsql]
        PostgreSQL[(PostgreSQL)]
        MCP[MCP server: stdio / read-only]
        Web --> Auth --> API --> UseCases
        UseCases --> Rules
        UseCases --> DB --> PostgreSQL
        MCP -->|hashed read token| API
    end
    API --> Assistant[Bounded read-only assistant orchestration]
    Assistant --> Provider[IAIProvider]
    Provider -. explicit opt-in .-> Cloud[OpenAI Responses / Gemini generateContent]
    Assistant --> UseCases
```

## Backend projects

| Project | Responsibility | Dependencies |
| --- | --- | --- |
| Domain | Entities, decimal conversion, requirements, matching, FEFO plans | .NET only |
| Application | Validation, owner filtering, orchestration, DTOs, AI contract | Domain, EF query abstractions |
| Infrastructure | DbContext, migrations, Identity persistence, HTTP providers | Application, PostgreSQL/Identity |
| API | HTTP, identity, cookies, CSRF, tokens, limits, errors, OpenAPI | Infrastructure and Application |

`IKitchenDatabase` deliberately exposes EF query abstractions rather than a generic repository hiding useful query composition. No Npgsql or provider SDK types leak into Domain. A later split into feature-specific services is straightforward; distributing these modules would not presently add value.

## Frontend

Standalone, lazy-loaded pages use Angular Signals for shared/local state, Reactive Forms for primary editors, RxJS/HttpClient for HTTP, CDK focus trapping for dialogs, and Material's progress indicator/theme. There are no external fonts, stock-photo requests, or analytics. Illustrations and icons are local CSS/SVG/emoji, not externally hosted images.

`Auth` bootstraps CSRF/session state. Feature routes have an auth guard. `KitchenStore` refreshes backend-derived state after successful writes and exposes loading/errors/notices. A generation counter prevents a late request from repopulating a signed-out user's state. No inventory cache or bearer credential is written to browser localStorage.

## Write lifecycle

1. Authenticate the cookie and validate anti-CSRF token.
2. Reject read-token mutations before entering a use case.
3. Validate DTO ranges and resolve referenced entities under the current user.
4. Begin a database transaction and obtain a per-user advisory lock.
5. Re-read current stock; validate version for batch edits; calculate deterministic changes.
6. Update inventory and append audit entries in the same transaction.
7. Commit or roll everything back; return consistent Problem Details on failure.

Normal isolation is PostgreSQL read committed. Because the lock is acquired before reading mutable state and every same-user application write follows this boundary, concurrent consumption cannot both succeed against the same pre-write stock. A hashed 64-bit lock key collision can cause unnecessary serialization, not cross-user access.

## Operating constraints

This release is for one local instance with modest household-sized data. Pantry/history APIs are paginated; catalogue, recipe, plan and shopping collections are currently whole-user reads. A larger service should add query-level paging/filtering, request cancellation propagation, richer per-ingredient stock thresholds, and an observability budget before expanding scale.

No background notification task, file-storage service, public deployment, GitHub automation, or external client registration is created automatically.
