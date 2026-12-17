# ADR-0014: AnticipationRequest is a sealed class with Create and Restore factories

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec FR-1, FR-2; plan sections 4 and 5; ADR-0010, ADR-0011; card #8

## Context
`AnticipationRequest` has an identity (sellerId, receivableId) and changes status over time. Two different situations create an object: a new request from a client, which must be validated, and an existing item read from DynamoDB, which was valid when it was saved but may now be past due.

## Decision
We will make `AnticipationRequest` a `sealed class` with private setters and two factories: `Create`, which validates and calculates the discount, and `Restore`, which rebuilds a stored request without validation and without recalculating anything.

## Options considered
1. **Sealed class with `Create` and `Restore`** - state changes only through methods; the repository can rebuild any stored item; no `with` expression to bypass the rules. Slightly more code.
2. **Immutable record where each change returns a copy** - concise and easy to reason about; `with` can create an invalid or inconsistent copy, and there is still the question of how to rebuild stored items.

## Consequences
- **Good:** An object created with `Create` is always valid. An old REJECTED item, with a past due date, loads without errors. `Money` is still the `readonly record struct` of ADR-0010.
- **Bad / trade-offs:** `Restore` skips validation, so only the repository adapter should call it.
- **What we will need to watch:** Use `Restore` only in Infrastructure. Application code must always use `Create`.

## Notes
The stored discount is trusted by `Restore`. The Infrastructure layer must convert the stored number back to `Money`.
