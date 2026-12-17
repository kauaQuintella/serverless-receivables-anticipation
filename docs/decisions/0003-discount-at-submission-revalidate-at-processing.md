# ADR-0003: Calculate the discount at submission and re-validate rules at processing

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-1, BR-2, BR-4, AC-4, AC-5, section 8; plan flows 1 and 3; card #<n>

## Context
A request is accepted synchronously, then processed later through SQS. Time passes between the two steps, so a request valid at submission may be invalid at processing (for example, a due date that becomes "today" or "in the past" after midnight). SQS also delivers at least once, so processing may run twice for the same message.

## Decision
We will calculate and store the discount when the request is submitted, and re-validate the business rules (BR-2) when the message is processed.

At processing, the service sets the status to APPROVED if the rules still pass, or REJECTED if not. The update is conditional on `status = PENDING`, so a second delivery changes nothing.

## Options considered
1. **Discount at submission, re-validate at processing** - the seller sees the discount right away; the processing step is small; the discount can become stale if the request is later rejected.
2. **Calculate everything at processing** - one place for all rules; the API response has no discount, which is a poor experience.
3. **No re-validation at processing** - simplest; every request ends APPROVED, so the asynchronous step adds no value and edge cases are ignored.

## Consequences
- **Good:** Fast feedback to the seller. The edge case from the spec (date rollover in the queue) is handled and testable. Processing is idempotent.
- **Bad / trade-offs:** A REJECTED request still carries a stored discount. The validation rules are used by two entry points, so they must live in the Domain layer.
- **What we will need to watch:** "Today" must come from `IClock` (UTC), so tests can control time.

## Notes
This replaces an earlier draft of BR-4 that calculated the discount only at processing. See the spec for the current wording.