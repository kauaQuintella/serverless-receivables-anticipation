# Plan: <feature name>

Spec: `docs/spec.md`
Status: Draft | Agreed
Last updated: <date>

> Describe HOW. Every decision here should trace back to the spec.

## 1. Summary
<!-- 3-4 sentences: the approach in plain language. -->

## 2. Architecture overview
```mermaid
flowchart LR
  Client --> API
  API --> Domain
```
<!-- Replace with the real diagram. -->

## 3. Tech stack
| Area | Choice | Why |
|------|--------|-----|
| Language / runtime | | |
| Compute | | |
| Storage | | |
| Messaging | | |
| Infra as code | | |
| Tests | | |

## 4. Layers and responsibilities
| Layer | Responsibility | May depend on |
|-------|----------------|---------------|
| Domain | | nothing |
| Application | | Domain |
| Infrastructure | | Application, Domain |
| Functions | | Application |

## 5. Data model
<!-- Tables, keys, attributes. Explain the partition key and how idempotency is enforced. -->

## 6. Key flows
### Flow 1: <name>
1. 
2. 

## 7. Error handling and idempotency
<!-- Retries, duplicates, poison messages, dead-letter queue. -->

## 8. Testing strategy
| Level | What | Tools |
|-------|------|-------|
| Unit | domain and application rules | |
| Integration | repository vs local database | |
| Smoke | end-to-end in Docker | |

## 9. Infrastructure and running locally
<!-- Template location, docker compose, environment variables. -->

## 10. Decisions
<!-- Link ADRs: [0001 - title](decisions/0001-title.md) -->

## 11. Risks and trade-offs
| Risk / trade-off | Mitigation |
|------------------|------------|
| | |

## 12. Traceability
| Spec item | Where it is implemented | Test |
|-----------|-------------------------|------|
| AC-1 | | |
