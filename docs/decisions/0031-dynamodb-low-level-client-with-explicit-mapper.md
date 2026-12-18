# ADR-0031: The adapter uses the low-level DynamoDB client with an explicit mapper

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan sections 4 and 5; ADR-0002, ADR-0014, ADR-0017, ADR-0025; card #10

## Context
The adapter must save and read `AnticipationRequest`, and it must use two conditional expressions: `attribute_not_exists(sellerId)` on create and `status = :pending` on the status update. The aggregate is in the Domain layer, which must not reference the AWS SDK, and it has private setters and a `Restore` factory (ADR-0014).

## Decision
We will use the low-level client (`IAmazonDynamoDB`) with `PutItem`, `GetItem` and `UpdateItem`. A small mapper inside Infrastructure converts between `AnticipationRequest` and `Dictionary<string, AttributeValue>`, and rebuilds the aggregate with `Restore`.

## Options considered
1. **Low-level client with an explicit mapper** - every request and every expression is visible and easy to explain; Domain stays free of SDK attributes; a little more code.
2. **Object persistence model (`DynamoDBContext` with attributes)** - less mapping code; it needs SDK attributes on the Domain class, which breaks its purity, or a second set of classes to map anyway. Conditional expressions are also less direct.

## Consequences
- **Good:** The adapter shows exactly what is sent to DynamoDB. The Domain layer is unchanged. The client is an interface, so the tests can pass any client.
- **Bad / trade-offs:** More manual code, and the attribute names exist as strings.
- **What we will need to watch:** Keep the attribute names in one place (constants) so the mapper and the expressions cannot drift apart. `status` is a reserved word, so expressions use a name placeholder.

## Notes
The SDK package (`AWSSDK.DynamoDBv2`) is referenced only by Infrastructure.
