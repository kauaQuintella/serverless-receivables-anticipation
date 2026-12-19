# ADR-0043: Strict camelCase JsonDocument parsing for the request body

- **Status:** Accepted
- **Date:** 2026-12-19
- **Related:** spec BR-5; ADR-0023, ADR-0037; card #11, issue #26

## Context
ADR-0037 defines the JSON contract for creating an anticipation request: camelCase fields, `faceValue` as a JSON number (never a string), `dueDate` in exact `yyyy-MM-dd` format, and missing or blank `sellerId`/`receivableId` passed through to the Domain layer (BR-5). Default `System.Text.Json` deserialization makes it harder to distinguish missing value types from defaults, and requires extra converters to reject invalid formats cleanly without catching exceptions for normal bad requests.

## Decision
We will parse `request.Body` with `JsonDocument` into an explicit `CreateAnticipationHttpRequest` DTO using these rules:
- The JSON root must be an object (`{ ... }`).
- Property names must match exact camelCase (`sellerId`, `receivableId`, `faceValue`, `dueDate`).
- `faceValue` must exist, have `JsonValueKind.Number`, and fit in `decimal` via `TryGetDecimal` (never `double` or `float`).
- `dueDate` must exist, have `JsonValueKind.String`, and pass `DateOnly.TryParseExact(..., "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, ...)`.
- `sellerId` and `receivableId` may be missing or `null` (passed as `null` so Domain rule BR-5 rejects them); any other non-string JSON type is a body error.
- Any body error returns HTTP `400` with the single error code `"InvalidRequestBody"` and one short generic message, without calling the service.

## Options considered
1. **Strict `JsonDocument` parser with one generic message** - short, explicit, no float/double coercion, easy to read and explain line by line, matches ADR-0037 strictly.
2. **`JsonSerializer.Deserialize` with custom converters** - standard serializer pattern, but adds boilerplate converters and hides missing-field checks.
3. **Case-insensitive property names or per-field error messages** - slightly more forgiving or descriptive for callers, but looser than the agreed camelCase contract and not required by ADR-0037.

## Consequences
- **Good:** Every parsing rule is visible in one small method. Invalid money strings (like `"abc"` or `"1000"`) and bad dates are rejected deterministically before calling Application.
- **Bad / trade-offs:** Callers get one generic message for any `"InvalidRequestBody"` error rather than a field-specific hint, and wrong property casing (like `SellerId`) is rejected.
- **What we will need to watch:** If the API contract ever adds new request fields, update both `CreateAnticipationHttpRequest` and the parser method.

## Notes
For Domain validation errors (`ValidationError`), specific per-error messages still live in `ValidationErrorMapper` (ADR-0018, issue #26).
