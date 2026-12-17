# ADR-0013: Process does nothing and returns false when the request is not PENDING

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec FR-2, BR-4, AC-4, AC-5; plan flow 3; ADR-0003; card #8

## Context
SQS delivers at least once, so the processing step may run twice for the same request. The final state must be the same as running it once (AC-4). The aggregate needs a clear behavior when `Process` is called on a request that is already APPROVED or REJECTED.

## Decision
We will give the aggregate a `Process(today)` method. If the status is PENDING, it re-validates the rules, sets APPROVED or REJECTED, and returns `true`. If the status is anything else, it changes nothing and returns `false`.

## Options considered
1. **No-op returning `false`** - a repeated delivery is harmless and needs no error handling; the boolean tells the caller whether something changed.
2. **Throw `InvalidOperationException`** - makes misuse visible; a normal duplicate delivery would become an error, retries and DLQ noise.
3. **No `Process`; the service calls `Approve()` or `Reject()`** - the aggregate stays simple; the revalidation logic moves to the service and is easier to get wrong.

## Consequences
- **Good:** Idempotency is part of the domain, and it is easy to test (AC-4). The DynamoDB conditional update on `status = PENDING` protects the database as a second layer (ADR-0003).
- **Bad / trade-offs:** A `false` result can be ignored by mistake.
- **What we will need to watch:** The processing service must save only when `Process` returns `true`. The discount stays as calculated at submission, even for REJECTED requests.

## Notes
A request that was APPROVED stays APPROVED even if "today" is later than its due date, because only PENDING requests are processed.
