# ADR-0016: ValidationError is an enum

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec BR-2, BR-5, AC-2; ADR-0011; card #8

## Context
ADR-0011 decided that `Validate` returns a list of validation errors and `Create` throws `DomainValidationException` carrying those errors. It explicitly left the representation of each error open. We need a clear, minimal representation that tests and outer layers can rely on without putting presentation text in the Domain layer.

## Decision
We will represent each validation failure as a member of `public enum ValidationError`:
- `SellerIdRequired`
- `ReceivableIdRequired`
- `FaceValueNotPositive`
- `DueDateInThePast`
- `TermTooLong`

`DomainValidationException` exposes `IReadOnlyList<ValidationError> Errors` and builds its `Message` by joining the enum names with `", "` (for example, `"FaceValueNotPositive, DueDateInThePast"`). No human-readable sentences live in the Domain layer.

## Options considered
1. **Enum `ValidationError` (chosen)** - smallest and simplest; type-safe in unit tests; keeps UI/HTTP wording out of the Domain. Outer layers must map enum values to HTTP 400 messages.
2. **Record with enum code and message** - gives ready-made messages for HTTP 400; adds an extra type and couples Domain to presentation wording.
3. **Plain string messages** - zero new types; fragile in tests and mixes presentation text into the Domain.

## Consequences
- **Good:** Tiny, pure-domain design. Unit tests assert exact enum values without fragile string matching.
- **Bad / trade-offs:** `DomainValidationException.Message` contains enum names rather than full sentences, and the API layer (card #11) must map each enum value to user-facing text.
- **What we will need to watch:** Keep the mapping in the API/Functions layer complete whenever a new `ValidationError` member is added.

## Notes
Closes the open question noted in ADR-0011.
