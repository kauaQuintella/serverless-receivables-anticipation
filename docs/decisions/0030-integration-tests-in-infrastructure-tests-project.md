# ADR-0030: Integration tests live in a new tests/Infrastructure.Tests project

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec AC-3, AC-4; plan section 8; ADR-0017, ADR-0025; card #10

## Context
The DynamoDB adapter is where idempotency is really enforced: the conditional write and the conditional status update. A mocked repository cannot prove them, so they need tests against a real DynamoDB (DynamoDB Local). The plan lists "Integration: repository vs local database" but defines only `Domain.Tests` and `Application.Tests`.

## Decision
We will create a new test project, `tests/Infrastructure.Tests`, that references `Infrastructure`, `Application` and `Domain`. The integration tests of the repository go there.

## Options considered
1. **New project `tests/Infrastructure.Tests`** - tests sit next to the layer they test; the layering rules stay intact; one more project in the solution.
2. **Inside `Application.Tests`** - no new project; `Application.Tests` would have to reference `Infrastructure`, which breaks the rule that tests mirror the layers.
3. **No integration tests now (wait for the smoke test, card 14)** - saves time today; the conditional writes of AC-3 and AC-4 stay untested until late, and card 14 is the first one cut when time is short.

## Consequences
- **Good:** The most important behavior of the adapter is tested directly. `dotnet test` at the solution root, CI and the Docker `tests` service pick up the new project with no changes.
- **Bad / trade-offs:** The tests need DynamoDB Local running (`docker compose up -d dynamodb`). A plain `dotnet test` without it fails on these tests.
- **What we will need to watch:** CI already starts a DynamoDB Local container, and the Docker `tests` service sets `DYNAMODB_ENDPOINT`, so both should work. Keep the default endpoint `http://localhost:8000` for local runs.

## Notes
This adds a project that was not in the plan, so the plan (section 8) should mention it.
