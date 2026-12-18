# ADR-0024: CreateAnticipationRequestResult is a sealed record with Outcome and static factories

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec AC-1, AC-2, AC-3; ADR-0018; card #9

## Context
ADR-0018 decided that the create service returns a result object containing an outcome (`Created`, `AlreadyExists`, or `Invalid`), the `AnticipationRequest` when there is one, and the list of `ValidationError` values when invalid. We need a concrete C# shape for this result type that prevents invalid states (for example, `Created` with a `null` request).

## Decision
We will define `public enum CreateAnticipationOutcome { Created, AlreadyExists, Invalid }` and `public sealed record CreateAnticipationRequestResult` with `Outcome`, `AnticipationRequest? Request`, and `IReadOnlyList<ValidationError> Errors`, a private constructor, and three static factory methods: `Created(AnticipationRequest request)`, `AlreadyExists(AnticipationRequest request)`, and `Invalid(IReadOnlyList<ValidationError> errors)`.

## Options considered
1. **Single sealed record with `Outcome` enum, private constructor, and static factories** - matches ADR-0018 directly; prevents inconsistent combinations; makes the Lambda handler (card 11) a straightforward `switch (result.Outcome)`. `Request` remains nullable on the type.
2. **Abstract base record with three derived sealed records** - compiler enforces non-nullable `Request` on `Created`/`AlreadyExists` and non-nullable `Errors` on `Invalid`; adds 4 types instead of 2 and uses subtype pattern matching instead of an `Outcome` enum.
3. **Single record with a public constructor** - minimal boilerplate; allows callers or tests to construct broken combinations such as `Outcome = Created` with `Request = null`.

## Consequences
- **Good:** Invalid result states cannot be constructed. Clear, readable call sites in both the service and unit tests.
- **Bad / trade-offs:** `Request` is typed as `AnticipationRequest?`, so consumers check `Outcome` first.
- **What we will need to watch:** Keep `Errors` non-null (`Array.Empty<ValidationError>()`) when `Outcome` is `Created` or `AlreadyExists`.

## Notes
Implements the concrete C# representation left open by ADR-0018.
