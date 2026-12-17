# ADR-0008: Round to 2 decimals, half away from zero

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec section 9; plan section 9; card #7

## Context
The discount formula can produce more than two decimal places (for example `100 * 0.02 * 1 / 30 = 0.0666...`). We must choose how to round to cents. The .NET default for `Math.Round` on decimals is "to even" (banker's rounding), which gives `0.125` as `0.12`.

## Decision
We will round money to 2 decimals using `MidpointRounding.AwayFromZero`, so `0.125` becomes `0.13`. Rounding happens once, when a `Money` value is created.

## Options considered
1. **`AwayFromZero`** - the usual school rule (half goes up); easy to explain and check by hand; slightly biased upward over many values.
2. **`ToEven` (the .NET default)** - statistically neutral; surprises people who expect `0.125` to become `0.13`.

## Consequences
- **Good:** Results match what a person expects when checking with a calculator. This closes the rounding suggestion in the plan.
- **Bad / trade-offs:** A small upward bias for exact halves. Irrelevant at MVP scale.
- **What we will need to watch:** Round only once, at the end. Do not create `Money` from intermediate results, and keep intermediate values as `decimal`.

## Notes
The test case `1.25 * 0.1 * 30 / 30 = 0.125` was chosen because it gives different results for the two options, so it would catch a wrong rounding mode.
