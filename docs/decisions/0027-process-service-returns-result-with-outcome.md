# ADR-0027: The process service returns a result with an outcome

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec AC-4, AC-5; plan flow 3; ADR-0013, ADR-0018, ADR-0025; card #28

## Context
Processing a message has three normal results: the request was approved, the request was rejected, or there was nothing to do because it was already processed. The last case includes losing the update race against another worker. Tests, logs and the Lambda handler (card 12) need to tell these cases apart.

## Decision
We will make the process service return a result with an outcome: `Approved`, `Rejected` or `AlreadyProcessed`. Both "the request was not PENDING" and "`TryUpdateStatusAsync` returned `false`" give `AlreadyProcessed`, not an error.

## Options considered
1. **Result with an outcome** - consistent with ADR-0018; every case is visible and testable; one more type.
2. **A `bool`** - the smallest code; it cannot say whether the request was approved or rejected.
3. **Nothing (`void`)** - the simplest; tests can only inspect the repository, and logs say nothing about what happened.

## Consequences
- **Good:** A repeated delivery ends as a normal, tested outcome, which is what AC-4 asks for. The handler can log the outcome.
- **Bad / trade-offs:** One more type to maintain.
- **What we will need to watch:** A missing request is still an exception (ADR-0026), and storage errors propagate so SQS retries.

## Notes
The exact C# shape of the result is not part of this decision. Following ADR-0024 is the natural choice.
