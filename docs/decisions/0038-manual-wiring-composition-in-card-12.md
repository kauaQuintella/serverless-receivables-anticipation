# ADR-0038: The handler takes its service in the constructor; the real wiring comes in card 12

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan section 4; AGENTS.md architecture rules; ADR-0020; cards #11 and #12

## Context
Lambda creates the handler class itself and needs a parameterless constructor. The real handler needs a repository, a clock, the options and a publisher. The SQS publisher does not exist until card 12, and the rule is not to add packages or layers that are not in the plan.

## Decision
We will write the handler as a plain C# class whose constructor receives `CreateAnticipationRequestService`. We will not use a dependency injection container or a Lambda framework. The parameterless constructor that builds the real objects from environment variables is written in card 12, when the SQS publisher exists.

## Options considered
1. **Plain C# with constructor injection; real wiring in card 12** - no extra package; nothing hidden; easy to test; the handler cannot run in the cloud before card 12.
2. **`Microsoft.Extensions.DependencyInjection`** - the usual container; a new package and a startup class that nothing needs yet.
3. **`Amazon.Lambda.Annotations` (source generator)** - less boilerplate; it hides the wiring and generates code, which is hard to explain line by line.

## Consequences
- **Good:** Few moving parts, and the owner can explain every line. Tests create the handler with fakes.
- **Bad / trade-offs:** The deployed handler is not complete until card 12.
- **What we will need to watch:** Card 12 must add the parameterless constructor and read `TABLE_NAME`, `MONTHLY_RATE`, `DYNAMODB_ENDPOINT` and the queue variables. No fake publisher should reach the cloud.

## Notes
A container can be added later if the number of objects grows.
