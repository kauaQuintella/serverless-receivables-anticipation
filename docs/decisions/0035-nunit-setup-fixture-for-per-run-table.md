# ADR-0035: Manage the per-run integration test table in an NUnit SetUpFixture

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** ADR-0030, ADR-0033; card #10

## Context
ADR-0033 requires the DynamoDB integration tests to create a uniquely named table once per test run and delete it at the end. We need to decide where that setup and teardown code lives in `tests/Infrastructure.Tests`.

## Decision
We will place the DynamoDB client creation, unique table creation, and table deletion inside a dedicated NUnit `[SetUpFixture]` (`DynamoDbTestFixture`) in the `Infrastructure.Tests` namespace.

## Options considered
1. **Dedicated `[SetUpFixture]` (`DynamoDbTestFixture`)** - runs once per test run for the whole assembly, matching ADR-0033; keeps table lifecycle separate from test assertions and scales if more repository test classes are added.
2. **`[OneTimeSetUp]` / `[OneTimeTearDown]` inside `DynamoDbRequestRepositoryTests`** - avoids static properties on a fixture, but ties table creation to a single test class and duplicates setup if another class is added later.

## Consequences
- **Good:** Clean separation between test environment lifecycle and repository behavior tests; one table per test run regardless of how many test classes exist.
- **Bad / trade-offs:** Test classes read the shared client and table name from static properties on `DynamoDbTestFixture`.
- **What we will need to watch:** Keep `DynamoDbTestFixture` in the `Infrastructure.Tests` namespace so NUnit runs it around all integration tests in that namespace, and use unique `Guid`-based `sellerId` values in every test so tests remain isolated.

## Notes
Accepted as part of card #10 planning.
