# ADR-0037: The API uses explicit DTOs and a fixed error body

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec AC-1, AC-2, AC-3; plan sections 6 and 7; ADR-0011, ADR-0018, ADR-0032; cards #11 and #26

## Context
The handler turns the outcomes of the create service into HTTP responses. The API contract is what clients depend on, so it should not change by accident when the Domain changes. `Money` is a struct and the aggregate has private setters, so serializing them directly would expose internal details.

## Decision
We will define explicit DTO records in the Functions layer, with camelCase JSON.
- **Request body:** `sellerId`, `receivableId`, `faceValue` (a JSON number) and `dueDate` (`yyyy-MM-dd`).
- **Success body (201 for a new request, 200 for an existing one):** `sellerId`, `receivableId`, `faceValue`, `dueDate`, `status`, `discount` and `createdAt` (ISO 8601).
- **Error body (400):** `{ "errors": [ { "code": "...", "message": "..." } ] }`, with all errors listed. The code is the name of the `ValidationError`.
- A body that cannot be used (empty, bad JSON, missing `faceValue` or `dueDate`, wrong types, bad date format) is a 400 with the single code `InvalidRequestBody`.

## Options considered
1. **Explicit DTOs and a fixed error body** - the contract is stable and independent of the Domain; the text of the errors lives in Functions (ADR-0018); more small types.
2. **Serialize Domain or Application types directly** - less code; the API changes whenever the Domain changes, and `Money` serializes in an awkward way.
3. **Problem Details (RFC 7807) for errors** - a standard format; heavier than an MVP needs, with fields we would not use.

## Consequences
- **Good:** Stable, easy to document and easy to test. The text of each error is in one place (issue #26).
- **Bad / trade-offs:** The DTOs must be kept in sync with the model by hand.
- **What we will need to watch:** Document the contract in the README. A new `ValidationError` value needs a message (a test guards this).

## Notes
The `status` text uses the same words as the stored value (`PENDING`, `APPROVED`, `REJECTED`, ADR-0032). A missing `sellerId` or `receivableId` is not a body error: the Domain rejects it (BR-5).
