# ADR-0011: Validation returns a list of errors; Create throws if the list is not empty

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-2, BR-4, AC-2; plan flows 1 and 3; ADR-0003; card #8

## Context
The same rules (BR-2) are used in two places. At submission, an invalid request must produce a validation error and nothing is saved (AC-2). At processing, an invalid request must become REJECTED, not crash the worker (BR-4). We need one way to report errors that works for both.

## Decision
We will provide a `Validate` method that returns a list of validation errors, and a `Create` factory that calls it and throws `DomainValidationException` (carrying the errors) when the list is not empty.

The submission service can catch the exception, or call `Validate` first, and return a validation error. The processing step calls `Validate` and sets REJECTED when the list is not empty.

## Options considered
1. **`Validate` returns a list; `Create` throws if not empty** - processing can reject without exceptions; all errors are reported together; `Create` still makes an invalid object impossible. Two entry points to understand.
2. **`Create` returns a result object (request or errors)** - no exceptions at all; needs a new result type and more code around it.
3. **Only exceptions, and processing catches them** - the smallest code; uses exceptions for a normal business outcome (a rejected request) and reports only the first error.

## Consequences
- **Good:** One set of rules for both entry points. The caller sees every error at once. An invalid `AnticipationRequest` cannot exist.
- **Bad / trade-offs:** The caller of `Create` must handle the exception.
- **What we will need to watch:** The Application layer must translate the exception into a validation response (HTTP 400 in the plan), and must not let it become a 500.

## Notes
The form of each error (enum, code or message) is not part of this decision.
