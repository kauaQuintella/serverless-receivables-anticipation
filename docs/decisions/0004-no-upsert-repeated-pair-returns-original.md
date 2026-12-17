# ADR-0004: No upsert, a repeated pair returns the original request

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec FR-3, AC-3, section 8; plan flow 2; card #<n>

## Context
A seller may send the same (sellerId, receivableId) again, possibly with a different value or due date. We must decide whether the new data updates the existing request or is ignored. Updating raises many new questions: can an APPROVED request change, is the discount recalculated, does a new message go to the queue?

## Decision
We will not update existing requests. When the pair already exists, the service returns the original request unchanged, ignores the new data and queues nothing.

## Options considered
1. **Return the original, ignore new data** - simple, safe and fully idempotent; the seller gets no error when the data differs and may not notice that it was ignored.
2. **Upsert (overwrite the existing request)** - lets the seller correct mistakes; needs rules for each status and for recalculating the discount, and risks changing a request that is already being processed.
3. **Reject a repeated pair with a conflict error** - clear feedback; this breaks the spec, which says a repeat returns the existing request (FR-3).

## Consequences
- **Good:** Matches the spec and the acceptance criteria. Few edge cases and easy tests.
- **Bad / trade-offs:** A seller cannot correct a wrong value. They would need a new receivableId, or a future "cancel" or "update" feature.
- **What we will need to watch:** Whether the API should signal that the data differed. This is a next step, not part of the MVP.

## Notes
Update and cancel flows are listed as future work for the README.