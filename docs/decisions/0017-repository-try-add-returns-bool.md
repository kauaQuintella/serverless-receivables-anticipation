# ADR-0017: The repository reports a duplicate with TryAddAsync returning a bool

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec FR-3, AC-3; plan flow 2; ADR-0002, ADR-0004; card #9

## Context
A repeated (sellerId, receivableId) must return the original request and queue nothing (FR-3). The check and the save must be one atomic step, because two identical requests can arrive at the same time. The repository interface belongs to the Application layer, so it must not mention DynamoDB.

## Decision
We will give `IRequestRepository` a `TryAddAsync(request)` method that returns `true` when the request was saved and `false` when the pair already exists. When it returns `false`, the service calls `GetAsync(sellerId, receivableId)` and returns the original request.

## Options considered
1. **`TryAddAsync` returns a bool; the service then calls `GetAsync`** - maps directly to the conditional write of ADR-0002 and to Flow 2 of the plan; the interface is small; the duplicate path costs one extra read.
2. **`AddIfNotExistsAsync` returns the existing item** - one call; a write method that secretly reads, and the return type has to say whether the item is new or old.
3. **The service calls `GetAsync` first, then `AddAsync`** - the easiest to read; it has a race: two requests can both see "not found" and both save, which breaks idempotency.

## Consequences
- **Good:** Idempotency is decided by the database in one step. The service logic is easy to test with a mocked repository.
- **Bad / trade-offs:** A duplicate needs two calls to the database.
- **What we will need to watch:** The DynamoDB adapter (card 10) must use `attribute_not_exists(sellerId)` and return `false` only when that condition fails. Any other error must propagate. If `GetAsync` returns nothing after `false` (it should not happen, because the MVP has no delete), the service should fail loudly.

## Notes
The service never calls `TryAddAsync` for an invalid request (AC-2).
