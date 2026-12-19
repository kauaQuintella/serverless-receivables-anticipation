# Architecture Decision Records (ADRs)

Short records of important decisions: what we chose, why, and what it costs.
Copy `0000-template.md`, number it in sequence (`0001-...`), and add it to the index below.

## When to write one
- A choice between real alternatives (e.g. one table or two, SQS standard or FIFO).
- A rule that shapes the code (e.g. pure domain layer, idempotency strategy).
- Anything you would otherwise have to re-explain later.

## Ideas for this project
- How idempotency is enforced (conditional write on a deterministic key)
- Pure domain layer and ports and adapters
- At-least-once delivery and idempotent processing
- DynamoDB key design
- Local-first development with Docker

## Index
| ADR                                                                    | Title                                                                                 | Status   |
| ---------------------------------------------------------------------- | ------------------------------------------------------------------------------------- | -------- |
| [0001](0001-fixed-monthly-rate-from-environment%20copy.md)             | Fixed monthly rate loaded from environment                                            | Accepted |
| [0002](0002-dynamodb-composite-key.md)                                 | DynamoDB table key is sellerId (partition) and receivableId (sort)                    | Accepted |
| [0003](0003-discount-at-submission-revalidate-at-processing.md)        | Calculate the discount at submission and re-validate rules at processing              | Accepted |
| [0004](0004-no-upsert-repeated-pair-returns-original.md)               | No upsert, a repeated pair returns the original request                               | Accepted |
| [0005](0005-money-allows-zero-and-negative-values.md)                  | Money does not reject zero or negative values                                         | Accepted |
| [0006](0006-money-has-no-currency.md)                                  | Money has no currency                                                                 | Accepted |
| [0007](0007-discount-calculator-takes-days-to-due.md)                  | DiscountCalculator receives the number of days, not the dates                         | Accepted |
| [0008](0008-round-half-away-from-zero-to-two-decimals.md)              | Round to 2 decimals, half away from zero                                              | Accepted |
| [0009](0009-discount-calculator-is-a-static-class.md)                  | DiscountCalculator is a static class                                                  | Accepted |
| [0010](0010-money-as-readonly-record-struct.md)                        | Money is a readonly record struct                                                     | Accepted |
| [0011](0011-validate-method-and-create-throws.md)                      | Validation returns a list of errors; Create throws if the list is not empty           | Accepted |
| [0012](0012-dateonly-for-dates.md)                                     | DateOnly for due date and "today", DateTimeOffset for createdAt                       | Accepted |
| [0013](0013-process-is-a-noop-when-not-pending.md)                     | Process does nothing and returns false when the request is not PENDING                | Accepted |
| [0014](0014-aggregate-is-a-sealed-class-with-create-and-restore.md)    | AnticipationRequest is a sealed class with Create and Restore factories               | Accepted |
| [0015](0015-validate-empty-seller-and-receivable-ids.md)               | Validate that sellerId and receivableId are not empty or blank                        | Accepted |
| [0016](0016-validation-error-is-an-enum.md)                            | ValidationError is an enum                                                            | Accepted |
| [0017](0017-repository-try-add-returns-bool.md)                        | The repository reports a duplicate with TryAddAsync returning a bool                  | Accepted |
| [0018](0018-service-returns-a-result-with-outcome.md)                  | The create service returns a result with an outcome                                   | Accepted |
| [0019](0019-publish-failure-propagates-request-stays-pending.md)       | If publishing fails after saving, the exception propagates                            | Accepted |
| [0020](0020-queue-message-carries-only-ids.md)                         | The queue message carries only sellerId and receivableId                              | Accepted |
| [0021](0021-iclock-exposes-only-utcnow.md)                             | IClock exposes only UtcNow                                                            | Accepted |
| [0022](0022-async-methods-accept-cancellation-token.md)                | Async methods in Application accept an optional CancellationToken                     | Accepted |
| [0023](0023-create-command-carries-decimal-face-value.md)              | CreateAnticipationRequestCommand carries decimal FaceValue                            | Accepted |
| [0024](0024-result-record-with-outcome-and-factory-methods.md)         | CreateAnticipationRequestResult is a sealed record with Outcome and static factories  | Accepted |
| [0025](0025-repository-try-update-status-is-conditional.md)            | The repository saves a status change with a conditional TryUpdateStatusAsync          | Accepted |
| [0026](0026-missing-request-at-processing-throws.md)                   | A message for a request that does not exist makes processing fail                     | Accepted |
| [0027](0027-process-service-returns-result-with-outcome.md)            | The process service returns a result with an outcome                                  | Accepted |
| [0028](0028-process-result-record-with-outcome-and-factory-methods.md) | ProcessAnticipationRequestResult is a sealed record with Outcome and static factories | Accepted |
| [0029](0029-process-command-is-a-sealed-record-with-ids.md)            | ProcessAnticipationRequestCommand is a positional sealed record with ids              | Accepted |
| [0030](0030-integration-tests-in-infrastructure-tests-project.md)      | Integration tests live in a new tests/Infrastructure.Tests project                    | Accepted |
| [0031](0031-dynamodb-low-level-client-with-explicit-mapper.md)         | The adapter uses the low-level DynamoDB client with an explicit mapper                | Accepted |
| [0032](0032-explicit-storage-formats.md)                               | Values are stored with explicit formats                                               | Accepted |
| [0033](0033-table-name-from-options-and-per-run-test-table.md)         | The table name comes from options, and each test run creates its own table            | Accepted |
| [0034](0034-awssdk-dynamodbv2-v3.md)                                   | Use AWSSDK.DynamoDBv2 3.7.x in Infrastructure                                         | Accepted |
| [0035](0035-nunit-setup-fixture-for-per-run-table.md)                  | Manage the per-run integration test table in an NUnit SetUpFixture                    | Accepted |
| [0036](0036-http-api-v2-event.md)                                      | The handler uses the HTTP API (payload format v2) event                               | Accepted |
| [0037](0037-explicit-dtos-and-error-body-contract.md)                  | The API uses explicit DTOs and a fixed error body                                     | Accepted |
| [0038](0038-manual-wiring-composition-in-card-12.md)                   | The handler takes its service in the constructor; the real wiring comes in card 12    | Accepted |
| [0039](0039-unexpected-errors-propagate-from-handler.md)               | Unexpected errors propagate out of the handler                                        | Accepted |
| [0040](0040-functions-tests-in-new-project.md)                         | Handler tests live in a new tests/Functions.Tests project                             | Accepted |
| [0041](0041-register-lambda-serializer-attribute-now.md)               | Register LambdaSerializer attribute in Functions now                                  | Accepted |
| [0042](0042-single-parameter-api-gateway-handler.md)                   | API Gateway handler takes only the request event                                      | Accepted |
| [0043](0043-strict-jsondocument-request-body-parsing.md)               | Strict camelCase JsonDocument parsing for the request body                            | Accepted |
