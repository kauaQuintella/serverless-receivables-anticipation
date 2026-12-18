# ADR-0019: If publishing fails after saving, the exception propagates

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec section 8; plan sections 7 and 11; AC-1, AC-3; card #9

## Context
The service saves the request and then sends a message. Saving and sending are two separate operations, so the second can fail after the first has succeeded. A transactional outbox is out of scope for the MVP.

## Decision
We will let the exception from the publisher propagate. The caller gets an error, and the saved request stays PENDING.

## Options considered
1. **Let the exception propagate** - honest and simple; the failure is visible to the client and to the logs.
2. **Catch it, log it and return `Created`** - the client sees success; a message is lost and nobody knows.
3. **Try to delete the saved request** - tries to restore the previous state; needs a delete method and creates a second failure path if the delete fails too.

## Consequences
- **Good:** No hidden failures. No extra code paths to test.
- **Bad / trade-offs:** A resend of the same request returns the existing PENDING item and queues nothing (AC-3), so that request stays PENDING forever. This is a known limitation of the MVP.
- **What we will need to watch:** Write this limitation in the spec (section 8) and in the README. The next step to fix it is a transactional outbox or DynamoDB Streams.

## Notes
The test for this case checks that the exception propagates and that the request was saved exactly once.
