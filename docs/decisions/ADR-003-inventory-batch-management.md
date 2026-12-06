# ADR 003 — Preserve batches and audit history

**Status: accepted.** A catalogue ingredient is not a stock balance. Separate purchases retain quantity, unit, location and dates. Consumption uses FEFO across usable compatible batches, with unknown dates last and expired batches excluded. Every change appends an audit entry. A per-user database transaction lock serializes writes; an additional batch version catches stale manual edits. Soft deletion retains historical meaning. Decimal unit conversions never invent density or package sizes.
