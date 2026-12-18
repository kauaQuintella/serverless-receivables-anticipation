# ADR-0020: The queue message carries only sellerId and receivableId

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** plan flows 1 and 3, section 1; ADR-0003; card #9

## Context
After saving a request, the service sends a message so that the processing step can approve or reject it. The processor must re-validate the rules with the current date (BR-4), and SQS can deliver the same message more than once.

## Decision
We will send only `sellerId` and `receivableId` in the message. The processor reads the current request from DynamoDB.

## Options considered
1. **Only the two ids** - the message is small; the processor always works with the current status, which supports idempotent processing; it needs one extra read.
2. **The whole request** - no extra read; the processor can work from a stale copy, and the message format must change whenever the request changes.

## Consequences
- **Good:** One source of truth (the database). A duplicate or late message cannot bring old data back. A very small message contract.
- **Bad / trade-offs:** One extra read per message.
- **What we will need to watch:** The message format (for example, JSON with two fields) is defined in card 12. `IRequestPublisher` should not know about SQS.

## Notes
This confirms the plan suggestion marked "(suggestion)" in section 6.
