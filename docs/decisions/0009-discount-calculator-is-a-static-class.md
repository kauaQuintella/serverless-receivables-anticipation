# ADR-0009: DiscountCalculator is a static class

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-1; plan section 4; card #7

## Context
`DiscountCalculator` is a domain service with a single formula. It has no state, does no I/O and has no dependencies, because the rate and the days come in as parameters.

## Decision
We will implement `DiscountCalculator` as a static class with a pure method.

## Options considered
1. **Static class** - the smallest code; tests call it directly; it cannot be replaced with a mock.
2. **Instance class with an interface** - allows mocking and injection; adds an interface and a registration for a function that has nothing to replace.

## Consequences
- **Good:** Less code, nothing to wire, easy tests. The services in the Application layer simply call it.
- **Bad / trade-offs:** Application tests use the real calculator instead of a mock. This is fine because it is a pure function.
- **What we will need to watch:** If the pricing logic ever needs configuration or different strategies (for example, a rate per seller), change it to an instance with an interface.

## Notes
The architecture rule "Domain has no I/O" still holds: a static pure function does not break it.
