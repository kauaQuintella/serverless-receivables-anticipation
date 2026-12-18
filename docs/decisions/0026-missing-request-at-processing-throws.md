# ADR-0026: A message for a request that does not exist makes processing fail

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec section 8; plan section 7; ADR-0019, ADR-0020; card #28

## Context
The queue message carries only `sellerId` and `receivableId` (ADR-0020), so the processor reads the request from the database. A message may point to a request that cannot be found. The MVP has no delete feature, so this means a bad message or a bug, not a normal case.

## Decision
We will throw an exception when `GetAsync` returns nothing. The message returns to the queue, is retried, and ends in the dead-letter queue after the configured attempts.

## Options considered
1. **Throw an exception** - the failure is visible in the logs and the DLQ, so someone can investigate; the message is retried a few times uselessly.
2. **Return a `NotFound` outcome and let the message be deleted** - no retries and no noise; a lost or broken message disappears silently.

## Consequences
- **Good:** Nothing is lost without a trace. It uses the DLQ for what it was made for.
- **Bad / trade-offs:** A few useless retries before the message reaches the DLQ.
- **What we will need to watch:** Write this case in the spec (section 8). If a delete or cancel feature is added later, revisit this decision.

## Notes
This is the same reasoning as ADR-0019: unexpected situations are exceptions, and normal business outcomes are values.
