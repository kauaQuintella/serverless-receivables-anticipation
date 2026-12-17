# ADR-0007: DiscountCalculator receives the number of days, not the dates

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-1; plan sections 4 and 9; ADR-0003; card #7

## Context
The discount is `faceValue * monthlyRate * daysToDue / 30` (BR-1). The calculator needs the number of days until the due date. That number depends on "today", and today must come from `IClock` so tests can control time. The Domain layer must not read the clock.

## Decision
We will give `DiscountCalculator.Calculate` the face value, the monthly rate and the number of days to due (`daysToDue`). The caller computes the days from the due date and "today".

## Options considered
1. **`Calculate(faceValue, monthlyRate, daysToDue)`** - the calculator is a pure formula with no date logic; tests need only numbers; the days calculation must live somewhere else and be tested there.
2. **`Calculate(faceValue, monthlyRate, today, dueDate)`** - one call does everything; but the calculator now mixes date rules with the formula, and its tests need dates.

## Consequences
- **Good:** The formula is easy to test with a simple table of numbers. The Domain stays free of the clock, as the architecture rules require.
- **Bad / trade-offs:** Computing the days is a separate step that can be wrong.
- **What we will need to watch:** Card 8 must compute `daysToDue` from the due date and today, and test the edge cases: due today gives 0 days, and the 180-day limit.

## Notes
Negative `daysToDue` or a negative rate are programming errors for the calculator, so it throws `ArgumentOutOfRangeException`. A due date in the past is handled earlier, as a validation error (BR-2).
