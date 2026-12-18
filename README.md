# Serverless Receivables Anticipation

A small serverless service that accepts **receivables-anticipation requests**, validates them, computes the discount, stores them without duplicates, and processes them asynchronously, even when the same message is delivered twice.

Built with **spec-driven development**, a **Kanban board** (GitHub Projects) and **AI assistance**. The goal is learning and a clear engineering process, not feature count.

> **Context:** a seller wants cash now for an invoice that will only be paid later. The funder pays early, at a discount, and receives the full amount at maturity. The business rules here are simplified assumptions for the exercise, not real financial or regulatory rules.

---

## Quick start (for reviewers)

**Requirements:** [Docker](https://docs.docker.com/get-docker/) with Docker Compose, and the [.NET 10 SDK](https://dotnet.microsoft.com/download) (only to run tests on your machine). No AWS account needed.

```bash
git clone https://github.com/kauaQuintella/serverless-receivables-anticipation.git
cd serverless-receivables-anticipation

# 1. Configure local environment (dummy credentials, local endpoints)
cp .env.example .env

# 2. Start the local emulators and create the table and queues
docker compose up -d dynamodb sqs dynamodb-init

# 3. Run the unit tests
dotnet test
```

Or run everything inside Docker, with no local .NET needed:

```bash
docker compose up --build
```

> The integration tests (`tests/Infrastructure.Tests`) need DynamoDB Local, so run step 2 before `dotnet test`.

Stop and clean up:

```bash
docker compose down -v
```

---

## How it works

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

1. **Create:** the API receives `sellerId`, `receivableId`, face value and due date. It validates, calculates the discount, saves the request as `PENDING` and queues a message.
2. **Process:** a second Lambda reads the queue, re-validates the rules with today's date and sets the status to `APPROVED` or `REJECTED`.
3. **Failures:** messages that keep failing go to a dead-letter queue (DLQ).

### Business rules (simplified)

| ID | Rule |
|----|------|
| BR-1 | `discount = faceValue × monthlyRate × daysToDueDate / 30` (simple interest), rounded to 2 decimals |
| BR-2 | Reject if the due date is in the past, the value is zero or negative, or the term is over 180 days |
| BR-3 | The monthly rate is fixed and loaded from configuration (`MONTHLY_RATE`, e.g. `0.02`) |
| BR-4 | Discount is calculated at submission. Processing re-validates BR-2 and sets the final status |
| BR-5 | `sellerId` and `receivableId` must not be empty or blank |

Full details: [`docs/specs/001-anticipation-request/spec.md`](docs/specs/001-anticipation-request/spec.md) and [`plan.md`](docs/specs/001-anticipation-request/plan.md).

---

## Key design decisions

| Topic | Decision | Why |
|-------|----------|-----|
| **Idempotent create** | DynamoDB `PutItem` with `attribute_not_exists(sellerId)`. Key: `sellerId` (partition) + `receivableId` (sort) | A repeated pair returns the original request and queues nothing |
| **Idempotent processing** | Status update only works from `PENDING` (conditional update) | SQS delivers at least once. Processing twice gives the same final state |
| **Queue type** | SQS **standard** + DLQ, not FIFO | Idempotent consumer makes duplicates and reordering safe |
| **Pure domain** | Domain layer has no AWS SDK and no I/O. Time comes from an injected `IClock` | Easy to test, including the "date rollover" case |
| **Ports and adapters** | Application defines interfaces. Infrastructure implements them (DynamoDB, SQS) | Dependencies point inward only |
| **Money** | `decimal`, rounded to 2 decimals (`MidpointRounding.AwayFromZero`) | Avoids floating-point errors |

### Known limitation

If the request is saved but the queue send fails, it stays `PENDING` and a resend does not queue it again. Accepted for the MVP. Next step: transactional outbox or DynamoDB Streams.

---

## Project structure

```
src/
  Domain/            Money, AnticipationRequest, DiscountCalculator, rules (pure C#)
  Application/       Use cases, interfaces (repository, publisher, clock)
  Infrastructure/    DynamoDB repository and SQS publisher (adapters)
  Functions/         Thin Lambda handlers and dependency injection
tests/
  Domain.Tests/          Unit tests (NUnit, FluentAssertions)
  Application.Tests/     Unit tests with NSubstitute mocks
  Infrastructure.Tests/  Integration tests against DynamoDB Local
infra/                   SAM / CloudFormation template
docs/
  constitution.md        Non-negotiable project principles
  specs/                 spec.md and plan.md per feature
  decisions/             Architecture decision records (ADRs)
AI_USAGE.md              Log of how AI was used and verified
AGENTS.md                Short rules for AI tools
```

---

## Tech stack

- **Language / runtime:** C#, .NET 10 (`net10.0`)
- **Cloud:** AWS Lambda, API Gateway, DynamoDB, SQS (standard + DLQ)
- **Infrastructure as code:** AWS SAM / CloudFormation
- **Local environment:** Docker Compose with DynamoDB Local and ElasticMQ
- **Tests:** NUnit, FluentAssertions 7.x, NSubstitute

## Configuration

Set in `.env` (copy from `.env.example`):

| Variable | Purpose |
|----------|---------|
| `DYNAMODB_ENDPOINT` | DynamoDB Local URL |
| `SQS_ENDPOINT` | ElasticMQ URL |
| `MONTHLY_RATE` | Fixed monthly rate, e.g. `0.02` |
| AWS credentials / region | Dummy values, for local use only |

Never commit real credentials. IAM in the template follows least privilege.

---

## Process

- **Spec before code:** [`constitution.md`](docs/constitution.md) → `spec.md` → `plan.md` → tasks → implementation.
- **Tests first** for domain logic. One card, one branch, one PR.
- **Kanban board:** Backlog, Ready, In Progress, In Review, Done (WIP: 2 in progress, 1 in review).
- **AI usage:** every AI session is logged in [`AI_USAGE.md`](AI_USAGE.md), with what was asked, what was changed or rejected, and how it was verified.

## Scope

**Built:** create endpoint, idempotent storage, asynchronous processing, DLQ, SAM template, tests.

**Studied only (not built):** CQRS read model with DynamoDB Streams and RDS, Step Functions, Cognito, Kinesis, Datadog, CI/CD pipeline.

## Next steps

- Transactional outbox (or DynamoDB Streams) to close the "saved but not queued" gap
- Step Functions workflow for validate → approve or reject
- Structured logging with correlation id
- CI/CD and observability

## License

See [`LICENSE`](LICENSE).