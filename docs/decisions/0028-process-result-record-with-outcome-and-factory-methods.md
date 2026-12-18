# ADR-0028: ProcessAnticipationRequestResult is a sealed record with Outcome and static factories

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec AC-4, AC-5; plan flow 3; ADR-0024, ADR-0027; card #28

## Context
ADR-0027 decided that `ProcessAnticipationRequestService` returns a result with an outcome (`Approved`, `Rejected`, or `AlreadyProcessed`), leaving the exact C# representation open and noting ADR-0024 as the natural pattern. Unlike creation, processing also has a lost-race path (`TryUpdateStatusAsync` returning `false`) where the winning worker's final item is not loaded.

## Decision
We will define `public enum ProcessAnticipationOutcome { Approved, Rejected, AlreadyProcessed }` and `public sealed record ProcessAnticipationRequestResult` with a single `public ProcessAnticipationOutcome Outcome { get; }` property, a private constructor, and three static factory methods: `Approved()`, `Rejected()`, and `AlreadyProcessed()`.

## Options considered
1. **Sealed record with `Outcome`, private constructor, static factories, and no `Request` property (chosen)** - consistent with ADR-0024; minimal; avoids carrying a null or stale `AnticipationRequest` when losing a concurrent update race.
2. **Include `AnticipationRequest? Request` on the result** - mirrors `CreateAnticipationRequestResult` fields; forces `Request` to be `null` (or costs an extra read) when `TryUpdateStatusAsync` returns `false`.
3. **Abstract base record with three derived sealed records** - avoids an enum; adds 4 types for a result that carries no extra data besides the outcome.

## Consequences
- **Good:** Small, immutable, consistent with `CreateAnticipationRequestResult`, and straightforward to handle with a `switch` in the SQS Lambda handler (card 12).
- **Bad / trade-offs:** Callers only get the outcome; if the handler wants to log IDs, it already has them from the command.
- **What we will need to watch:** Keep construction restricted to the static factory methods.

## Notes
Implements the C# representation left open by ADR-0027, following ADR-0024.
