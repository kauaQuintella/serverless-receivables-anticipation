# AGENTS.md: Serverless Receivables Anticipation (One-Day Technical Challenge)

## Purpose
A one-day technical challenge for a portfolio. It is a small, complete vertical slice of a
receivables-anticipation flow, built in .NET 10 on serverless AWS with spec-driven development and a Kanban board.
The owner must be able to explain every line. Favor clarity and small steps over cleverness.

## Domain (simplified assumptions, NOT real business or regulatory rules)
The rules are agreed in `docs/specs/001-anticipation-request/spec.md`. The spec wins over this section.
- An AnticipationRequest has sellerId, receivableId, faceValue, dueDate, status (and discount, createdAt).
- Status: PENDING -> APPROVED | REJECTED.
- Discount = faceValue * monthlyRate * daysToDue / 30 (simple interest), rounded to 2 decimals.
- Reject if dueDate is in the past, faceValue <= 0, or the term is over 180 days.
- Idempotent on (sellerId, receivableId): a repeat returns the existing request and queues nothing.
- Processing must be idempotent too, because SQS delivers at least once.

## Decisions already made (do not change without the owner)
Each one has an ADR in `docs/decisions/`.
- ADR-0001: one fixed monthly rate for all requests, read from the `MONTHLY_RATE` environment variable (example: `0.02`).
- ADR-0002: table `AnticipationRequests` with `sellerId` (partition key) and `receivableId` (sort key).
  Create uses a conditional write: `attribute_not_exists(sellerId)`.
- ADR-0003: the discount is calculated and stored at submission. At processing, the rules (BR-2) are checked again
  and the status becomes APPROVED or REJECTED. The status update is conditional on `status = PENDING`.
- ADR-0004: no upsert. A repeated pair returns the original request unchanged and queues nothing.

## Plan suggestions waiting for the owner's confirmation
Written in `plan.md` and marked "(suggestion)". Do not treat them as decided; confirm before relying on them.
- SQS standard queue (not FIFO), DLQ after 3 attempts, Lambda batch size 1.
- The queue message carries only `sellerId` and `receivableId`.
- HTTP responses: 201 created, 200 existing request returned, 400 validation error.
- Rounding mode `MidpointRounding.AwayFromZero`. "Today" is the UTC date from `IClock`.
- If saving works but queuing fails, the request stays PENDING (known MVP limitation).

## Stack
- C#, .NET 10 (target `net10.0`), AWS Lambda (API Gateway trigger and SQS trigger)
- DynamoDB (table AnticipationRequests), SQS (requests-queue + DLQ)
- SAM / CloudFormation in infra/template.yaml
- Tests: NUnit, FluentAssertions (pin 7.x), NSubstitute
- Local: Docker Compose with DynamoDB Local and ElasticMQ (SQS)

## Architecture rules
- Layers: Domain <- Application <- Infrastructure <- Functions. Dependencies point inward only.
- Domain has NO AWS SDK and no I/O. It does not read environment variables or the clock: it receives
  the rate and "today" as parameters.
- Application defines interfaces (IRequestRepository, IRequestPublisher, IClock) and the use cases
  (CreateAnticipationRequestService, ProcessAnticipationRequestService).
- Infrastructure holds the DynamoDB and SQS adapters and reads configuration (such as `MONTHLY_RATE`).
- Functions are thin handlers that only wire and call.
- Use a Money value object; never use floating point for money (use decimal).
- Inject the clock (IClock) so time-dependent rules are testable.
- Integration tests read `DYNAMODB_ENDPOINT` and `SQS_ENDPOINT` from the environment
  (defaults: http://localhost:8000 and http://localhost:9324).

## Local environment (what exists today)
- `docker-compose.yml` runs DynamoDB Local (`-inMemory -sharedDb`) and ElasticMQ.
- The `dynamodb-init` service waits for DynamoDB and creates the table `AnticipationRequests`
  (it does nothing if the table already exists). The data is in memory, so it is lost when the containers stop.
- The `tests` service waits for `dynamodb-init` to finish successfully.
- ElasticMQ has no queues configured yet (`requests-queue` and its DLQ come with the SQS card).
- Variables in `.env.example`: `DYNAMODB_PORT`, `SQS_PORT`, `AWS_*` (dummy values only),
  `DYNAMODB_ENDPOINT`, `SQS_ENDPOINT`, `MONTHLY_RATE`.
- Not verified yet: `docker compose up --build --exit-code-from tests` with a real .NET project,
  in case the finished `dynamodb-init` container stops the others. Fallback: `docker compose run --rm --build tests`.

## Repo layout
- src/Domain, src/Application, src/Infrastructure, src/Functions
- tests/Domain.Tests, tests/Application.Tests, tests/Infrastructure.Tests, tests/Functions.Tests
- infra/template.yaml
- docs/constitution.md: project principles (read first)
- docs/specs/001-anticipation-request/: spec.md, plan.md, tasks.md for this feature
- docs/specs/template/: blank templates. Copy them, never edit them.
- docs/decisions/: ADRs (0000-template.md is the template; 0001 to 0004 are written). Keep the index in its README up to date.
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
6. Board: the GitHub Project "kanban serverless-receivables-anticipation" of this repo (one board only).
   Columns: Backlog, Ready, In Progress, In Review, Done. WIP limit: 2 in progress, 1 in review.
7. Issue numbers are not the same as card numbers in tasks.md. Always use the issue number in branches and commits.
8. When a design choice has real alternatives, record it as an ADR in docs/decisions/ and add it to the index.
9. After each card, append an entry to AI_USAGE.md.

## Progress
`docs/specs/001-anticipation-request/tasks.md` is the source of truth. At the time of writing:
Domain, Application, the DynamoDB repository adapter (`Infrastructure`), and the API Gateway Lambda handler
(`Functions`, card #11 and issue #26) with their unit/integration test projects are implemented.
The next cards are the SQS publisher, `ProcessRequest` Lambda, and DLQ (card #12), followed by the SAM template (card #13).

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
- Answer the owner in English, with short and simple sentences. The owner is learning, so explain terms the first time.
- The owner has little time: prefer the smallest working MVP and do not add extra features.

## Commands
- Build: `dotnet build`
- Test: `dotnet test`
- Start local services and create the table: `docker compose up -d dynamodb sqs dynamodb-init`
- Check table creation: `docker compose logs dynamodb-init`
- Load local env (do NOT do this in the terminal used for AWS CLI or SAM): `set -a; source .env; set +a`
- Full verification, as CI and a recruiter would run it: `docker compose up --build --exit-code-from tests`
- Stop and clean: `docker compose down -v`
- Package and deploy: `sam build` then `sam deploy --guided`
- Local invoke: `sam local invoke <FunctionName> --event events/<file>.json`

## Out of scope (study only)
CQRS projection (DynamoDB Streams to RDS), Step Functions workflow, Cognito, Kinesis, Datadog, CI/CD with
CodePipeline / CodeBuild / SonarCloud. Do not implement these unless asked.