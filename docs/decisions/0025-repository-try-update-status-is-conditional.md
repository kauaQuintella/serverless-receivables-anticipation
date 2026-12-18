# ADR-0025: The repository saves a status change with a conditional TryUpdateStatusAsync

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec FR-2, BR-4, AC-4, section 8; plan sections 5 and 7; ADR-0003, ADR-0013; card #28

## Context
SQS delivers at least once, and two workers can receive the same message at the same time. If both read a PENDING request and both save their result, the last write wins and the final state may differ from processing once (AC-4). The repository interface belongs to the Application layer, so it must not mention DynamoDB.

## Decision
We will add `TryUpdateStatusAsync(sellerId, receivableId, newStatus)` to `IRequestRepository`. It returns `true` when the status was changed and `false` when the request was no longer PENDING. The adapter (card 10) will implement it as a conditional update on `status = PENDING`. Like the other methods, it accepts a `CancellationToken` (ADR-0022).

## Options considered
1. **`TryUpdateStatusAsync(ids, newStatus)` returns a bool** - writes only the status; the database decides who wins; the same style as `TryAddAsync` (ADR-0017).
2. **`TryUpdateAsync(request)` saves the whole aggregate with the same condition** - one call for any change; it can overwrite other fields, and it hides what actually changes.
3. **An unconditional `UpdateAsync`** - the simplest; two workers can overwrite each other, so AC-4 is not guaranteed under concurrency.

## Consequences
- **Good:** Idempotent processing is enforced by the database, with the aggregate's own check (ADR-0013) as a first layer. The discount and the other fields are never touched.
- **Bad / trade-offs:** A new repository method, with its own adapter code and test.
- **What we will need to watch:** The DynamoDB adapter must use the condition `status = :pending` and return `false` only when that condition fails. Any other error must propagate.

## Notes
Losing the race is a normal result, not an error (see ADR-0027).
