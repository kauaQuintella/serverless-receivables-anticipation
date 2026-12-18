# ADR-0033: The table name comes from options, and each test run creates its own table

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan sections 8 and 9; ADR-0002, ADR-0030; card #10

## Context
The integration tests need a table. Locally, `dynamodb-init` in Docker Compose creates `AnticipationRequests`, but the CI workflow only starts a DynamoDB Local container, with no init step, so that table would not exist on GitHub. In the cloud (card 13), the table name will also come from the template.

## Decision
We will give the repository a `TableName` from an options class, with the default `AnticipationRequests` (the variable `TABLE_NAME` will fill it when the application is wired). The integration test fixture creates its own table with a unique name and the same key schema, once per test run, and deletes it at the end.

## Options considered
1. **Table name from options; the fixture creates and deletes its own table** - works the same locally, in Docker and in CI; tests never see old data; the key schema is repeated in the fixture.
2. **Shared `AnticipationRequests` table with unique ids per test** - no schema in the tests; it needs an extra create-table step in CI, and a missing table gives a confusing failure.
3. **The fixture creates `AnticipationRequests` if it is missing** - no new CI step; the tests share one table that may be left with data, and the schema is still repeated.

## Consequences
- **Good:** No dependency on `dynamodb-init`, no changes to CI, no leftover data. The table name is already configurable for the SAM template.
- **Bad / trade-offs:** The key schema now exists in four places: Compose init script, the test fixture, the future SAM template and ADR-0002.
- **What we will need to watch:** If the key schema changes, change all of them. Reading `TABLE_NAME` happens in the wiring (card 11 or 12), not in the adapter.

## Notes
The test client is built explicitly with the endpoint from `DYNAMODB_ENDPOINT` (default `http://localhost:8000`) and dummy credentials, so it cannot reach a real AWS account.
