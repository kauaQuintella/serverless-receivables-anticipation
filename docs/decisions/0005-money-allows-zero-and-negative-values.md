# ADR-0005: Money does not reject zero or negative values

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-2, AC-2; plan section 4; card #7

## Context
The `Money` value object holds the face value and the discount. The spec says a request with a zero or negative value must be rejected with a validation error (BR-2, AC-2). We must decide which part of the code enforces "greater than zero": `Money` itself, or the `AnticipationRequest` aggregate (card 8).

## Decision
We will let `Money` hold any decimal value, including zero and negative numbers. The `AnticipationRequest` aggregate will check that the face value is greater than zero.

## Options considered
1. **`Money` throws on zero or negative values** - invalid money can never exist; but "zero or negative" is a business rule of the request, not a property of money, and the spec wants a validation error, not an exception thrown while building an object.
2. **`Money` accepts any decimal; the aggregate validates** - the rule lives next to the other rules in BR-2; `Money` stays a simple value; the risk is that someone forgets the check.

## Consequences
- **Good:** All BR-2 rules live in one place. A request with value `0` or `-5` produces a normal validation error and a REJECTED path, as the spec says. `Money` can still represent a zero discount (due date today).
- **Bad / trade-offs:** `Money` alone does not guarantee a positive amount.
- **What we will need to watch:** Card 8 must validate `faceValue > 0` and have a test for it (AC-2).

## Notes
A discount of zero is valid (the spec accepts a due date of today), so `Money` must be able to hold zero anyway.
