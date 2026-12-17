# ADR-0012: DateOnly for due date and "today", DateTimeOffset for createdAt

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-1, BR-2, section 8; plan sections 5 and 9; card #8

## Context
The rules compare the due date with "today" and count the days between them. A due date is a calendar day with no time of day. Using a type with a time and a time zone invites bugs, such as a request that is "in the past" only because of the hour or the zone.

## Decision
We will use `DateOnly` for the due date and for "today", and `DateTimeOffset` for `createdAt`. The caller passes all of them in, so the Domain never reads the clock.

Days to due is `dueDate.DayNumber - today.DayNumber`.

## Options considered
1. **`DateOnly` for the days, `DateTimeOffset` for `createdAt`** - matches the meaning of each value; the day count is simple integer arithmetic; maps to an ISO date string in DynamoDB (`2027-03-10`).
2. **`DateTimeOffset` for everything** - one type; the due date would carry a meaningless time, and every comparison needs the time stripped.

## Consequences
- **Good:** No time-of-day or time zone bugs in BR-2. Boundary tests (today, 180 days, 181 days) are exact.
- **Bad / trade-offs:** Two date types in the model. The Infrastructure layer must convert them to and from strings.
- **What we will need to watch:** "Today" comes from `IClock` in the Application layer. The plan suggests the UTC date. Confirm this in section 9 of the spec.

## Notes
A request created just before midnight and processed after it is the date rollover case in spec section 8. Passing "today" as a parameter makes it testable.
