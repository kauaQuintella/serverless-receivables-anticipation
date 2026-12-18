# ADR-0021: IClock exposes only UtcNow

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-2, section 8; plan sections 4 and 9; ADR-0012; card #9

## Context
The service needs the creation time and "today" (a date) for the rules. The Domain does not read the clock (ADR-0012), so the Application layer provides both through `IClock`. Tests must control time.

## Decision
We will define `IClock` with one member: `UtcNow`, a `DateTimeOffset`. "Today" is the UTC date of that instant, `DateOnly.FromDateTime(UtcNow.UtcDateTime)`.

## Options considered
1. **Only `UtcNow`** - one source of truth, so `createdAt` and "today" can never disagree around midnight; the service derives the date.
2. **`UtcNow` and `Today`** - the date is ready to use; two members that can drift apart in a fake clock, and an extra method to implement.

## Consequences
- **Good:** Small interface and a simple fake in tests. It settles the "UTC date" assumption of ADR-0012 and the plan.
- **Bad / trade-offs:** The date conversion lives in the service. A seller in another time zone may see a different local date than the system's.
- **What we will need to watch:** Write "today is the UTC date" in section 9 of the spec. The real clock (`SystemClock`) is added with the wiring, not in this card.

## Notes
The date rollover test uses a clock just after midnight UTC and a due date of the previous day, which must be rejected.
