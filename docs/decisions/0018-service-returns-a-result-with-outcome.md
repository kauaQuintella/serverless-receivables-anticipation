# ADR-0018: The create service returns a result with an outcome

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec AC-1, AC-2, AC-3; plan section 7; ADR-0011, ADR-0004; card #9

## Context
The create service has three normal results: a new request was created, the request already existed, or the input was invalid. The Lambda handler needs to turn each one into an HTTP response (201, 200 and 400 in the plan). Invalid input is an expected business case, not a crash.

## Decision
We will make the service return a result object with an outcome (`Created`, `AlreadyExists` or `Invalid`), the request when there is one, and the list of validation errors when the input is invalid.

## Options considered
1. **Result with an outcome** - the handler maps the outcome to a status code without guessing; all three cases are visible and tested; one extra type.
2. **Return the request and throw `DomainValidationException` for invalid input** - no extra type; the handler cannot tell 201 from 200, and exceptions are used for a normal case.
3. **Return only the request** - the smallest code; it cannot say whether the request is new, so the handler cannot choose 201 or 200.

## Consequences
- **Good:** The handler (card 11) is a simple `switch`. The same reasoning as ADR-0011: business outcomes are values, not exceptions.
- **Bad / trade-offs:** One more type to maintain.
- **What we will need to watch:** Unexpected failures (storage or queue errors) are still exceptions and are not part of the result (ADR-0019). The text of each `ValidationError` is created in the Functions layer, not here.

## Notes
The service uses the aggregate's validation (ADR-0011) to produce the `Invalid` outcome.
