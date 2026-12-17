# Tasks

Derived from `docs/specs/001-anticipation-request/spec.md` and `plan.md`. Each task is one GitHub issue (one Kanban card).
Timeboxes assume AI help. Split anything larger than 2 hours.

| #   | Block     | Type      | Task                                                                                          | Spec                   | Timebox | Issue | Status      |
| --- | --------- | --------- | --------------------------------------------------------------------------------------------- | ---------------------- | ------- | ----- | ----------- |
| 1   | Morning   | Spec      | Write spec.md with user stories and acceptance criteria                                       | all                    | 45 min  | #     | Done        |
| 2   | Morning   | Learn     | Eventual consistency, idempotency, at-least-once delivery in SQS                              | FR-3, AC-3, AC-4       | 45 min  | #     | Done        |
| 3   | Morning   | Learn     | Domain primer: anticipation, duplicata escritural, discount                                   | BR-1                   | 20 min  | #     | Done        |
| 4   | Morning   | Spec      | Write plan.md: architecture, data model, trade-offs                                           | all                    | 45 min  | #     | Done        |
| 5   | Morning   | Spec      | Derive tasks.md and create the GitHub issues from it                                          | -                      | 20 min  | #     | Done        |
| 5.1 | Morning   | Docs      | Write ADRs 0001 to 0004 (rate, table key, revalidation, no upsert)                            | BR-3, BR-4, FR-3       | 15 min  | #     | Done        |
| 5.2 | Morning   | Infra     | Local DynamoDB with Docker Compose and automatic table creation                               | plan 5, 9              | 30 min  | #     | Done        |
| 6   | Midday    | Build     | Solution skeleton with layers and test projects                                               | plan 4                 | 20 min  | #     | In progress |
| 7   | Midday    | Build     | Money value object and DiscountCalculator, tests first                                        | BR-1                   | 40 min  | #     | Todo        |
| 8   | Midday    | Build     | AnticipationRequest aggregate with validation rules and tests                                 | FR-1, FR-2, BR-2, AC-2 | 45 min  | #     | Todo        |
| 9   | Midday    | Build     | CreateAnticipationRequest service with idempotency (fake repository)                          | FR-3, BR-3, AC-1, AC-3 | 60 min  | #     | Todo        |
| 9.1 | Midday    | Build     | ProcessAnticipationRequest service: revalidate and set APPROVED or REJECTED (fake repository) | BR-4, AC-4, AC-5       | 45 min  | #     | Todo        |
| 10  | Afternoon | Build     | DynamoDB repository adapter with conditional write and conditional status update              | FR-3, AC-3, AC-4       | 40 min  | #     | Todo        |
| 11  | Afternoon | Build     | Lambda handler for API Gateway                                                                | AC-1, AC-2             | 20 min  | #     | Todo        |
| 12  | Afternoon | Build     | SQS publisher, ProcessRequest Lambda and DLQ                                                  | AC-1, AC-4, AC-5       | 40 min  | #     | Todo        |
| 13  | Afternoon | Infra     | SAM / CloudFormation template; deploy or run locally                                          | plan 9                 | 40 min  | #     | Todo        |
| 14  | Afternoon | Test      | Integration smoke test against local DynamoDB and SQS                                         | AC-3, AC-4             | 15 min  | #     | Todo        |
| 15  | Afternoon | Docs      | README with diagram, decisions and what I would do next                                       | -                      | 30 min  | #     | Todo        |
| 16  | Evening   | Portfolio | Record a 90-second demo walkthrough of the project                                            | -                      | 15 min  | #     | Todo        |
| 17  | Evening   | Portfolio | Write the case study page for the portfolio                                                   | -                      | 45 min  | #     | Todo        |

## Stretch
- Step Functions two-state flow
- Structured logging with correlation id

## Cut list (if behind)
Cut in this order: stretch items, integration test (14), DLQ, deployment (keep the template as documentation).
Never cut: the spec, the domain tests, the README.

## Notes
- Status values: Todo, In progress, In review, Done.
- Rows 5.1, 5.2 and 9.1 were added after the first draft. Row 5.2 was done before its issue existed.
- Link each task to the spec item it satisfies (FR-x / AC-x) in its issue. The Spec column is a shortcut.