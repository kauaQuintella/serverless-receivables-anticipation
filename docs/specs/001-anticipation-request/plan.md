# Plan: anticipation-request

Spec: `docs/specs/001-anticipation-request/spec.md`
Status: Draft
Last updated: 17/12/2026

> Describe HOW. Every decision here should trace back to the spec.
> Items marked **(suggestion)** are not decided yet. Confirm or change them.

## 1. Summary
- API Gateway → Lambda `CreateAnticipationRequest` (.NET 10): validates the request, calculates the discount, saves it as PENDING and queues a message.
- DynamoDB table `AnticipationRequests`, with a conditional write so the same (sellerId, receivableId) is never saved twice (FR-3).
- SQS `requests-queue` + Lambda `ProcessRequest`: re-validates the rules and sets APPROVED or REJECTED (BR-4). Failed messages go to a dead-letter queue (DLQ).
- One SAM / CloudFormation template (`infra/template.yaml`) for the cloud. Docker Compose for running locally.
- Unit tests with NUnit, FluentAssertions and NSubstitute on the Domain and Application layers.

## 2. Architecture overview
```mermaid
flowchart LR
  Client --> APIGW[API Gateway]
  APIGW --> Create[Lambda: CreateAnticipationRequest]
  Create -->|conditional write| DB[(DynamoDB: AnticipationRequests)]
  Create -->|send message| Q[SQS: requests-queue]
  Q --> Process[Lambda: ProcessRequest]
  Process -->|update status| DB
  Q -.->|after failed attempts| DLQ[SQS: DLQ]
```

## 3. Tech stack
| Area | Choice | Why |
|------|--------|-----|
| Language / runtime | C#, .NET 10 (`net10.0`) | Defined in AGENTS.md. |
| Compute | AWS Lambda (API Gateway trigger and SQS trigger) | Serverless, as the challenge requires. |
| Storage | DynamoDB, one table | Simple key-value access; conditional write gives idempotency. |
| Messaging | SQS standard queue + DLQ **(suggestion)** | FIFO is not needed: processing is idempotent, so duplicates and reordering are safe. |
| Infra as code | SAM / CloudFormation | Defined in the challenge. |
| Tests | NUnit, FluentAssertions 7.x, NSubstitute | Defined in AGENTS.md. |
| Local environment | Docker Compose: DynamoDB Local + ElasticMQ | Runs the same flow without an AWS account. |

## 4. Layers and responsibilities
| Layer | Responsibility | May depend on |
|-------|----------------|---------------|
| Domain | `Money`, `AnticipationRequest`, `AnticipationStatus`, `DiscountCalculator`, validation rules (BR-1, BR-2). Pure C#. Receives "today" as a parameter. | nothing |
| Application | Use cases (`CreateAnticipationRequestService`, `ProcessAnticipationRequestService`), interfaces `IRequestRepository`, `IRequestPublisher`, `IClock`, and the rate options. | Domain |
| Infrastructure | DynamoDB repository and SQS publisher (adapters), reading config from environment variables. | Application, Domain |
| Functions | Thin Lambda handlers. They read the event, call the service, return the response. Also wire dependency injection. | Application (and Infrastructure only to wire it) |

## 5. Data model
Table `AnticipationRequests`, one item per request.

| Attribute | Type | Notes |
|-----------|------|-------|
| `sellerId` | String | Partition key. |
| `receivableId` | String | Sort key. |
| `faceValue` | Number | Stored as decimal. |
| `dueDate` | String | ISO date, e.g. `2027-03-10`. |
| `status` | String | `PENDING`, `APPROVED` or `REJECTED`. |
| `discount` | Number | Calculated at submission (BR-1), rounded to 2 decimals. |
| `createdAt` | String | ISO 8601, UTC. |

**Idempotency on create:** `PutItem` with condition `attribute_not_exists(sellerId)`. If the condition fails, the item already exists, so the service reads it and returns it. Nothing is queued (FR-3, AC-3).

**Idempotency on processing:** the status update has the condition `status = PENDING`. If the item is already APPROVED or REJECTED, the message is ignored and the final state does not change (AC-4).

No secondary index: the MVP never lists requests by other fields.

## 6. Key flows
### Flow 1: Create request (happy path)
1. API Gateway sends the request to `CreateAnticipationRequest`.
2. The service validates the input (BR-2). If invalid, it returns a validation error and stops (AC-2).
3. It calculates the discount using the monthly rate from configuration (BR-1, BR-3).
4. It saves the item as PENDING with the conditional write.
5. It sends a message with `sellerId` and `receivableId` to `requests-queue` **(suggestion: the processor reads the rest from the database)**.
6. It returns the created request (AC-1).

### Flow 2: Duplicate request
1. Steps 1 to 3 are the same as in Flow 1.
2. The conditional write fails because the pair already exists.
3. The service reads the original item and returns it. Nothing is queued. A different value or due date is ignored (AC-3).

### Flow 3: Process message
1. `ProcessRequest` receives the message and loads the item.
2. If the status is not PENDING, it stops (already processed, AC-4).
3. It re-validates BR-2 using today's date.
4. It sets APPROVED if valid or REJECTED if not, using the condition `status = PENDING` (AC-5).

## 7. Error handling and idempotency
- **Duplicates on create:** handled by the conditional write (Flow 2).
- **Same message delivered twice:** the status update only works from PENDING, so the second delivery changes nothing.
- **Processing fails:** the message returns to the queue. After 3 attempts it goes to the DLQ **(suggestion)**. Lambda batch size 1 to keep it simple **(suggestion)**.
- **Saved but not queued:** the request stays PENDING. A resend returns the existing item and does not queue again. This is a known MVP limitation (spec section 8).
- **Invalid input:** returns a validation error, no write and no message.

HTTP responses **(suggestion)**: `201` created, `200` existing request returned, `400` validation error.

## 8. Testing strategy
| Level | What | Tools |
|-------|------|-------|
| Unit | Domain: `Money`, `DiscountCalculator`, validation rules, status. Application: create and process services with mocked repository, publisher and clock. | NUnit, FluentAssertions, NSubstitute |
| Integration | DynamoDB repository against DynamoDB Local (conditional write, conditional status update). | NUnit, Docker Compose |
| Smoke | Full flow in Docker (`docker compose up --build --exit-code-from tests`). Only if time allows. | Docker Compose |

Tests are written first where possible. Time is injected with `IClock`, so the "date rollover" case in the spec is testable.
Repository integration tests live in `tests/Infrastructure.Tests` and API Gateway handler unit tests live in `tests/Functions.Tests`.

## 9. Infrastructure and running locally
- **Cloud:** `infra/template.yaml` (SAM): table, queue, DLQ, two Lambdas, API, least-privilege IAM. Built after the code (card 13).
- **Local:** `docker compose up -d dynamodb sqs dynamodb-init` starts the emulators and creates the table.
- **Environment variables** (`.env.example`): `DYNAMODB_ENDPOINT`, `SQS_ENDPOINT`, `MONTHLY_RATE` (e.g. `0.02`), plus dummy AWS credentials and region for local use only.
- **Rounding:** 2 decimals; rounding mode `MidpointRounding.AwayFromZero` **(suggestion)**.
- **"Today":** UTC date, provided by `IClock` **(suggestion)**.

## 10. Decisions
<!-- Link ADRs: [0001 - title](decisions/0001-title.md) -->
To write, one short file each (only if time allows):
- 0001 - Fixed monthly rate loaded from environment (BR-3).
- 0002 - Table key: `sellerId` + `receivableId`.
- 0003 - Re-validate rules at processing, discount calculated at submission (BR-4).
- 0004 - No upsert: a repeated pair returns the original request.
- 0005 - SQS standard queue with an idempotent consumer **(suggestion)**.

## 11. Risks and trade-offs
| Risk / trade-off | Mitigation |
|------------------|------------|
| Saved in DynamoDB but the queue send fails, so the request stays PENDING. | Accepted for the MVP. Next step: transactional outbox or DynamoDB Streams. |
| Standard SQS can deliver duplicates and out of order. | Conditional status update makes processing idempotent. |
| Fixed rate is not realistic. | Accepted as a simplification (spec section 9). |
| `decimal` in DynamoDB Number may differ in precision from .NET. | Money is rounded to 2 decimals before saving; integration test checks it. |
| Little time. | Follow the cut list: stretch items, integration test, DLQ, then deployment. Never cut the spec, domain tests and README. |

## 12. Traceability
| Spec item | Where it is implemented | Test |
|-----------|-------------------------|------|
| FR-1, FR-2 | `AnticipationRequest`, `AnticipationStatus` | Domain tests |
| FR-3 | `CreateAnticipationRequestService`, DynamoDB repository | AC-3 tests |
| BR-1 | `DiscountCalculator` | Domain tests |
| BR-2 | Domain validation, used by both services | AC-2 tests |
| BR-3 | Rate options read from `MONTHLY_RATE` | Application tests |
| BR-4 | `ProcessAnticipationRequestService` | AC-4, AC-5 tests |
| AC-1 | `CreateAnticipationRequestService` | Application test |
| AC-2 | Domain validation + create service | Domain + Application tests |
| AC-3 | Create service + repository | Application + integration tests |
| AC-4 | Process service + conditional update | Application + integration tests |
| AC-5 | Process service | Application tests |