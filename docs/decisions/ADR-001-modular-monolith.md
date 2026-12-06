# ADR 001 — Modular monolith

**Status: accepted.** Four .NET layers provide boundaries without distributed deployments. Domain rules are framework-independent; application services use an EF query abstraction; infrastructure owns database and provider details. The API is a thin authenticated entry point. A household app does not justify microservices, queues, distributed transactions, or a generic repository hiding useful EF semantics. Split use-case services further as the domain grows, not the deployment topology prematurely.
