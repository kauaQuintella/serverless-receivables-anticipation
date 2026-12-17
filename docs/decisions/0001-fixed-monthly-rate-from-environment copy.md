# ADR-0001: Fixed monthly rate loaded from environment

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-1, BR-3, section 9; plan section 9; card #<n>

## Context
The discount formula needs a monthly rate (BR-1). The challenge does not say where the rate comes from. A real system would price each seller by risk, but this is a one-day MVP with simplified rules.

## Decision
We will use one fixed monthly rate for all requests, read from the `MONTHLY_RATE` environment variable (example value: `0.02`).

The rate is read once and passed to the application layer as an options object. The Domain layer receives it as a parameter and never reads the environment.

## Options considered
1. **Fixed rate from environment** - simplest, no extra storage, easy to test; the same rate for everyone, so it is not realistic.
2. **Rate per seller stored in DynamoDB** - closer to a real product; needs a second table or extra attributes, a lookup on every request, and new rules for missing sellers.
3. **Hardcoded constant in code** - even simpler; changing it needs a new build, and the value hides in the code.

## Consequences
- **Good:** Small and quick to build. The tests can pass any rate they want. The value changes without touching the code.
- **Bad / trade-offs:** No risk-based pricing. A changed rate applies only to new requests, not to old ones.
- **What we will need to watch:** The discount is stored at submission (see ADR-0003), so old items keep the rate that was used. The same variable must be declared in `infra/template.yaml` for the cloud.

## Notes
The 2% value is only an example, not a real market rate. See spec section 9 (Assumptions).