# ADR-0032: Values are stored with explicit formats

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan section 5; ADR-0008, ADR-0012; card #10

## Context
DynamoDB stores strings and numbers. If the SDK converts enums, decimals and dates with its defaults, the stored text depends on the enum member names, on the culture of the machine and on library behavior. The stored data lives longer than the code and must stay readable.

## Decision
We will write the values explicitly: `status` as `PENDING`, `APPROVED` or `REJECTED` (mapped by hand, not with the enum name); `faceValue` and `discount` as DynamoDB numbers written with the invariant culture; `dueDate` as a string `yyyy-MM-dd`; `createdAt` as an ISO 8601 string. Reading uses the same formats and the invariant culture. An unknown stored status is an error, not a default value.

## Options considered
1. **Explicit formats** - matches plan section 5; renaming an enum member cannot corrupt stored data; no culture surprises (for example, a comma as the decimal separator); a mapper to write and test.
2. **SDK defaults for enums and dates** - less code; the stored text follows the C# names and the SDK version, and a rename becomes a data migration.

## Consequences
- **Good:** Stable, readable data. Decimals round trip exactly (`0.07` stays `0.07`). A test can read the raw item and check the exact text.
- **Bad / trade-offs:** The mapper must be kept in sync with the model by hand.
- **What we will need to watch:** Use the invariant culture everywhere in the mapper. Test the round trip of decimals, dates and the creation time.

## Notes
Money is rounded to 2 decimals in the Domain (ADR-0008), so the stored numbers already have at most 2 decimals.
