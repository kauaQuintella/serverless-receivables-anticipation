# ADR-0034: Use AWSSDK.DynamoDBv2 3.7.x in Infrastructure

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** ADR-0031; card #10

## Context
`src/Infrastructure` needs the AWS DynamoDB SDK (`AWSSDK.DynamoDBv2`) to implement `IRequestRepository` using the low-level `IAmazonDynamoDB` client (ADR-0031). Two major versions exist: `3.7.*` and `4.*`.

## Decision
We will reference `AWSSDK.DynamoDBv2` version `3.7.*` in `src/Infrastructure/Infrastructure.csproj`, while keeping the mapper resilient to null or empty `Item` dictionaries on `GetItemResponse`.

## Options considered
1. **`AWSSDK.DynamoDBv2` `3.7.*`** - mature, widely documented, predictable dictionary initialization (`IsItemSet` and non-null `Item` dictionary).
2. **`AWSSDK.DynamoDBv2` `4.*`** - newest major SDK release, but introduces breaking collection-initialization changes (`GetItemResponse.Item` can be `null` when missing).

## Consequences
- **Good:** Stable, well-known API behavior for low-level requests, responses, and `ConditionalCheckFailedException`.
- **Bad / trade-offs:** Uses the 3.x major line rather than 4.x; upgrading later is straightforward because the SDK is isolated in `Infrastructure`.
- **What we will need to watch:** Keep `AWSSDK.DynamoDBv2` out of `Domain` and `Application`, and check `response.Item is null || response.Item.Count == 0` so future upgrades remain safe.

## Notes
Accepted as part of card #10 planning.
