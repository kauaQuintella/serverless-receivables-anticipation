# AGENTS.md: Serverless Receivables Anticipation (One-Day Technical Challenge)

## Purpose
It is a small, complete vertical slice of a receivables-anticipation flow, built in .NET 10 on serverless AWS with spec-driven development and a Kanban board. The owner must be able to explain every line. Favor clarity and small steps over cleverness.

## Domain (simplified assumptions, NOT real business or regulatory rules)
- An AnticipationRequest has sellerId, receivableId, faceValue, dueDate, status.
- Status: PENDING -> APPROVED | REJECTED.
- Discount = faceValue * monthlyRate * daysToDue / 30 (simple interest).
- Reject if dueDate is in the past, faceValue <= 0, or the term is over 180 days.
- Idempotent on (sellerId, receivableId): a repeat returns the existing request and queues nothing.
- Processing must be idempotent too, because SQS delivers at least once.
- These rules are placeholders until the owner agrees them in the spec. The spec wins over this section.

## Stack
- C#, .NET 10 (target `net10.0`), AWS Lambda (API Gateway trigger and SQS trigger)
- DynamoDB (table AnticipationRequests), SQS (requests-queue + DLQ)
- SAM / CloudFormation in infra/template.yaml
- Tests: NUnit, FluentAssertions (pin 7.x), NSubstitute
- Local: Docker Compose with DynamoDB Local and ElasticMQ (SQS)

## Architecture rules
- Layers: Domain <- Application <- Infrastructure <- Functions. Dependencies point inward only.
- Domain has NO AWS SDK and no I/O. Application defines interfaces (IRequestRepository, IRequestPublisher).
- Infrastructure holds the DynamoDB and SQS adapters. Functions are thin handlers that only wire and call.
- Use a Money value object; never use floating point for money (use decimal).
- Inject the clock (IClock) so time-dependent rules are testable.
- Integration tests read `DYNAMODB_ENDPOINT` and `SQS_ENDPOINT` from the environment
  (defaults: http://localhost:8000 and http://localhost:9324).

## Repo layout
- src/Domain, src/Application, src/Infrastructure, src/Functions
- tests/Domain.Tests, tests/Application.Tests
- infra/template.yaml
- docs/constitution.md: project principles (read first)
- docs/specs/001-anticipation-request/: spec.md, plan.md, tasks.md for this feature
- docs/specs/template/: blank templates. Copy them, never edit them.
- docs/decisions/: ADRs (0000-template.md is the template)
- AI_USAGE.md (repo root): log of AI use
- Dockerfile, docker-compose.yml, .env.example (copy to .env locally; never commit .env)
- .github/workflows (ci.yml, docker.yml), .github/ISSUE_TEMPLATE, .github/pull_request_template.md

## Workflow (Spec-Driven Development + Kanban)
1. Read docs/constitution.md, then docs/specs/001-anticipation-request/spec.md and plan.md before changing anything.
   If code and spec disagree, update the spec first.
2. Work on ONE card (GitHub issue) at a time. Do not start work that is not on the board.
3. Write or update tests first when possible, then implement, then run all tests.
4. Small commits. Branch name: `card/<issue-number>-short-slug`. Commit message ends with `(#<issue-number>)`.
5. One PR per card, with `Closes #<issue-number>` in the description.
6. Board columns: Backlog, Ready, In Progress, In Review, Done. WIP limit: 2 in progress, 1 in review.
7. After each card, append an entry to AI_USAGE.md.

## Definition of Done
Tests pass, PR merged, docs updated if needed, AI_USAGE.md entry added, and the owner can explain it.

## Rules for AI assistants
- Decisions belong to the owner. When a design choice has real alternatives, give 2-3 options with trade-offs,
  label your pick as a suggestion, and wait. Do not decide silently.
- Propose a short plan before large changes and wait for confirmation.
- Explain non-obvious code briefly, so the owner can learn from it.
- Do not add dependencies, services or layers that are not in the plan without asking.
- Keep the scope: the stretch items (Step Functions, structured logging) only after all main cards are done.
- Never write secrets, AWS keys or real account ids into files. Use environment variables and placeholders.
- IAM: least privilege only. Explain every permission you add.
- Do not claim something works unless the tests or a run show it. Say what was not verified.
- If a suggestion would break the layering rules above, say so instead of doing it.
- Write code, comments, docs and commit messages in English.

## Commands
- Build: `dotnet build`
- Test: `dotnet test`
- Start local services: `docker compose up -d dynamodb sqs`
- Load local env (do NOT do this in the terminal used for AWS CLI or SAM): `set -a; source .env; set +a`
- Full verification, as CI and a recruiter would run it: `docker compose up --build --exit-code-from tests`
- Stop and clean: `docker compose down -v`
- Package and deploy: `sam build` then `sam deploy --guided`
- Local invoke: `sam local invoke <FunctionName> --event events/<file>.json`

## Out of scope (study only)
CQRS projection (DynamoDB Streams to RDS), Step Functions workflow, Cognito, Kinesis, Datadog, CI/CD with
CodePipeline / CodeBuild / SonarCloud. Do not implement these unless asked.