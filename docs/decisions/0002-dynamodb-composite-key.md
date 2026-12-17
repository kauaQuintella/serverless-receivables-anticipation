# ADR-0002: DynamoDB table key is sellerId (partition) and receivableId (sort)

- **Status:** Accepted
- **Date:** 2026-12-17
- **Related:** spec FR-3, AC-3; plan section 5; card #<n>

## Context
Requests must be idempotent on the pair (sellerId, receivableId) (FR-3). The key design decides how we detect a duplicate and how simple the repository code is. The MVP only reads a request by its pair, so we do not need other access patterns.

## Decision
We will use one table, `AnticipationRequests`, with `sellerId` as the partition key and `receivableId` as the sort key.

Creating a request uses `PutItem` with the condition `attribute_not_exists(sellerId)`. If the condition fails, the pair already exists and the service reads and returns the original item.

## Options considered
1. **Composite key (sellerId + receivableId)** - the key matches the business rule; one conditional write enforces uniqueness; listing all requests of a seller is a simple query. Two key attributes to handle in code.
2. **Single key `sellerId#receivableId`** - one string key, a very simple lookup; the seller cannot be queried on its own, and the code must build and parse the string.
3. **Generated id (GUID) as key plus a second item for uniqueness** - flexible; needs a transaction or extra table, too much for the MVP.

## Consequences
- **Good:** Idempotency comes from the database, so two parallel requests cannot both succeed. No secondary index is needed.
- **Bad / trade-offs:** Lookups by other fields (for example, all PENDING requests) need a scan or a new index.
- **What we will need to watch:** A seller with a very large number of receivables could create a hot partition. This is not a concern at MVP scale.

## Notes
The table is created locally by the `dynamodb-init` service in `docker-compose.yml`. The same key schema must be copied into `infra/template.yaml`.