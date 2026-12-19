# ADR-0040: Handler tests live in a new tests/Functions.Tests project

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan section 8; ADR-0030; card #11

## Context
The handler maps outcomes to HTTP status codes and JSON bodies. This mapping is part of the API contract (201, 200, 400), so it needs tests. The plan lists only `Domain.Tests` and `Application.Tests`.

## Decision
We will create a new test project, `tests/Functions.Tests`, that references `Functions`, `Application` and `Domain`. The handler is tested with the real create service and fake repository, publisher and clock.

## Options considered
1. **New project `tests/Functions.Tests`** - tests sit next to the layer they test and the layering is kept; one more project in the solution.
2. **Inside `Application.Tests`** - no new project; `Application.Tests` would reference `Functions`, which breaks the layering.
3. **No handler tests** - saves time; the status codes and the JSON contract stay untested.

## Consequences
- **Good:** The contract of the API is checked on every run. `dotnet test`, CI and the Docker `tests` service pick up the project with no changes.
- **Bad / trade-offs:** More test code to maintain.
- **What we will need to watch:** These tests need no database, so they stay fast. Add a line about the project to plan section 8.

## Notes
The same reasoning as ADR-0030 for the integration tests.
