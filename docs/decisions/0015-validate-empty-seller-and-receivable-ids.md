# ADR-0015: Validate that sellerId and receivableId are not empty or blank

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-5, AC-2; plan section 5; ADR-0002; card #8

## Context
The pair (sellerId, receivableId) is the DynamoDB key (ADR-0002). DynamoDB does not accept empty strings as values of key attributes, so an empty id would fail later with a confusing storage error. The original BR-2 does not cover this case.

## Decision
We will reject a request whose `sellerId` or `receivableId` is null, empty or only whitespace, as a validation error. The ids stay plain `string` values. The rule is written in the spec as BR-5.

## Options considered
1. **Validate in the aggregate** - the error is clear and early; it is covered by the same rules and tests as the rest of BR-2; one more rule to maintain.
2. **Leave it to the Lambda handler** - keeps the Domain smaller; the rule can be forgotten or duplicated, and the Domain would accept requests that cannot be stored.

## Consequences
- **Good:** An empty id becomes a validation error (HTTP 400) instead of a storage error. The rule is tested with the other rules.
- **Bad / trade-offs:** The spec and the plan grow by one rule. Other checks (such as maximum length or format) are not covered and are out of scope for the MVP.
- **What we will need to watch:** AC-2 should mention blank ids. Trimming is not applied: a value with surrounding spaces and other characters is kept as it is.

## Notes
This decision changed the spec first, as the workflow in `AGENTS.md` requires.
