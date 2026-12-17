# Tasks

Derived from `docs/spec.md` and `docs/plan.md`. Each task is one GitHub issue (one Kanban card).
Timeboxes assume AI help. Split anything larger than 2 hours.

| # | Block | Type | Task | Timebox | Issue | Status |
|---|-------|------|------|---------|-------|--------|
| 1 | Morning | Spec | Write spec.md with user stories and acceptance criteria | 45 min | #  | Todo |
| 2 | Morning | Learn | Eventual consistency, idempotency, at-least-once delivery in SQS | 45 min | #  | Todo |
| 3 | Morning | Learn | Domain primer: anticipation, duplicata escritural, discount | 20 min | #  | Todo |
| 4 | Morning | Spec | Write plan.md: architecture, data model, trade-offs | 45 min | #  | Todo |
| 5 | Morning | Spec | Derive tasks.md and create the GitHub issues from it | 20 min | #  | Todo |
| 6 | Midday | Build | Solution skeleton with layers and test projects | 20 min | #  | Todo |
| 7 | Midday | Build | Money value object and DiscountCalculator, tests first | 40 min | #  | Todo |
| 8 | Midday | Build | AnticipationRequest aggregate with validation rules and tests | 45 min | #  | Todo |
| 9 | Midday | Build | CreateAnticipationRequest service with idempotency (fake repository) | 60 min | #  | Todo |
| 10 | Afternoon | Build | DynamoDB repository adapter with conditional write | 40 min | #  | Todo |
| 11 | Afternoon | Build | Lambda handler for API Gateway | 20 min | #  | Todo |
| 12 | Afternoon | Build | SQS publisher, ProcessRequest Lambda and DLQ | 40 min | #  | Todo |
| 13 | Afternoon | Infra | SAM / CloudFormation template; deploy or run locally | 40 min | #  | Todo |
| 14 | Afternoon | Test | Integration smoke test against local DynamoDB and SQS | 15 min | #  | Todo |
| 15 | Afternoon | Docs | README with diagram, decisions and what I would do next | 30 min | #  | Todo |
| 16 | Evening | Portfolio | Record a 90-second demo walkthrough of the project | 15 min | #  | Todo |
| 17 | Evening | Portfolio | Write the case study page for the portfolio | 45 min | #  | Todo |

## Stretch
- Step Functions two-state flow
- Structured logging with correlation id

## Notes
- Status values: Todo, In progress, In review, Done.
- Link each task to the spec item it satisfies (FR-x / AC-x) in its issue.
