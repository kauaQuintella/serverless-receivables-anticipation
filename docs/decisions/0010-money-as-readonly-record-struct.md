# ADR-0010: Money is a readonly record struct

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-1, section 9; plan section 4; ADR-0005, ADR-0006, ADR-0008; card #7

## Context
`Money` wraps a single `decimal` amount and needs value equality (for example, `new Money(10m) == new Money(10.00m)`), immutability, and guaranteed 2-decimal rounding upon creation (ADR-0008). We must choose which C# type construct to use for `Money`.

## Decision
We will implement `Money` as a `public readonly record struct` with a `public decimal Amount { get; }` property and an explicit `public Money(decimal amount)` constructor that rounds to 2 decimals (`MidpointRounding.AwayFromZero`).

## Options considered
1. **`public readonly record struct Money` with explicit constructor** - value type (no heap allocation), immutable, automatic value equality (`Equals`, `==`, `!=`, `GetHashCode`), and the explicit constructor ensures rounding cannot be bypassed; allows `default(Money)` (`Amount = 0m`), which is valid under ADR-0005.
2. **`public sealed record Money`** - reference type (heap-allocated) with automatic value equality; avoids `default(Money)`, at the cost of heap allocations and nullable reference handling.
3. **`public readonly struct Money : IEquatable<Money>`** - same value-type semantics as option 1 without `record` compiler generation, but requires writing `Equals`, `GetHashCode`, `==`, and `!=` by hand.

## Consequences
- **Good:** Small, immutable, zero heap allocation, and value equality works out of the box without boilerplate.
- **Bad / trade-offs:** `default(Money)` produces `Amount = 0m` without running the constructor, which is safe here because `0m` is valid and already has 2 or fewer decimal places.
- **What we will need to watch:** Keep `Amount` get-only (not `init` via a positional parameter) so callers cannot bypass rounding with a `with` expression.

## Notes
A positional `record struct Money(decimal Amount)` generates an `init` property, which would allow `money with { Amount = 10.005m }` to skip rounding. Using an explicit constructor with a `get`-only `Amount` property prevents that.
