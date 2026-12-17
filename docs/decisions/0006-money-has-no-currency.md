# ADR-0006: Money has no currency

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec section 9; plan section 4; card #7

## Context
A real money type usually carries a currency. The spec never mentions currency, and the exercise has one flow and one kind of amount.

## Decision
We will make `Money` a value object with only an amount. The system assumes one implicit currency.

## Options considered
1. **`Money` with amount and currency** - realistic and safe against mixing currencies; more code, more tests, and a currency would need to be an input, a stored attribute and part of the API, with nothing in the spec asking for it.
2. **`Money` with amount only** - smallest design that satisfies the spec; the currency is a hidden assumption.

## Consequences
- **Good:** Less code and fewer tests. Matches the "smallest working MVP" goal.
- **Bad / trade-offs:** The system cannot handle two currencies. Adding a currency later changes the type, the stored items and the API.
- **What we will need to watch:** Mention the single-currency assumption in the spec (section 9) or in the README, as a known simplification.

## Notes
The point of `Money` here is to use `decimal`, round correctly and avoid loose numbers, not to model currencies.
