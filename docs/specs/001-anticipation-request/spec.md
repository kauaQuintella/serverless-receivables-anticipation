# Spec: anticipation-request

Status: Agreed
Last updated: 17/12/2026

> Describe WHAT and WHY, not HOW. Write it in your own words. Keep it short.

## 1. Context and problem
<!-- Who has the problem, and why does it matter? 3-5 sentences. -->
Context: A small serverless service that accepts receivables-anticipation requests, applies business rules, and processes them asynchronously.

Problem: A seller wants cash now for an invoice that is paid later. The system must accept a request, validate it, compute the discount, store it without duplicates, and process it even when the same message arrives twice.

## 2. Goals
- The seller can request an anticipation by sending the amount and due date.
- The system validates each request and never creates duplicates.

## 3. Non-goals (out of scope)
- CQRS projection: DynamoDB Streams → Lambda → RDS read model.
- Step Functions state machine with retry, timeout and fallback.
- Cognito, Kinesis, Datadog, CodePipeline / CodeBuild / SonarCloud.

## 4. Actors
Seller, Funder, System

## 5. Functional requirements
| ID | Requirement |
|----|-------------|
| FR-1 | A request has sellerId, receivableId, face value and due date. |
| FR-2 | Status: PENDING → APPROVED or REJECTED. |
| FR-3 | Idempotent on the pair (sellerId, receivableId): a repeated request returns the existing one. |

## 6. Business rules
| ID | Rule |
|----|------|
| BR-1 | Discount = face value × monthly rate × days to due date / 30 (simple interest).  |
| BR-2 | Reject if the due date is in the past, the value is zero or negative, or the term is over 180 days. |
| BR-3 | The monthly interest rate is fixed and identical for all requests. |
| BR-4 | The discount is calculated at submission. During asynchronous processing, the system re-validates BR-2 and sets the status to APPROVED or REJECTED. |
| BR-5 | sellerId and receivableId must not be empty or blank. |

## 7. Acceptance criteria
<!-- Given / When / Then. Each one should map to at least one test. -->
- **AC-1** Given a valid request, when it is submitted, then its discount is calculated, it is stored as PENDING.
- **AC-2** Given a request with a zero or negative amount, a due date in the past, or a term exceeding 180 days, when it is submitted, then it is rejected with a validation error and nothing is queued.
- **AC-3** Given the same sellerId and receivableId submitted twice, when the second arrives, then the original request is returned and no second message is queued.
- **AC-4** Given a message delivered twice by SQS, when it is processed twice, then the final state is the same as processing it once.
- **AC-5** Given a message delivered once by SQS, when it is processed once, then the final state is APPROVED or REJECTED depending on whether the business rules are met.

## 8. Edge cases and failure modes
<!-- Duplicates, invalid input, partial failures, repeated messages... -->
- Date rollover in queue: A request submitted right before midnight passes initial validation, but by the time the SQS worker processes it, the due date is in the past (resulting in REJECTED).
- Same pair with a different value or due date: the original request is returned unchanged; the new data is ignored.
- If saving succeeds but queuing fails, the request stays PENDING, even if resent. Known limitation of the MVP.
- Saved but not queued: the error is returned to the caller and the request stays PENDING. A resend returns the existing request and does not queue again. Known MVP limitation.
- Message for a request that does not exist: processing fails, SQS retries, and the message ends in the DLQ.
- Two workers process the same request at the same time: only the first status update succeeds. The other one does nothing.

## 9. Assumptions
<!-- Simplifications that are NOT real business or regulatory rules. -->
- The monthly interest rate is a single fixed value loaded from environment configuration (e.g., 2% per month) rather than dynamically calculated per seller or risk profile.
- "Today" is the UTC date, taken from the clock. A due date of today is accepted (discount = 0).
- The discount is rounded to 2 decimal places.

## 10. Open questions
- None for the MVP.

## 11. Glossary
| Term | Meaning |
|------|---------|
| Receivables anticipation | A seller gets paid early for an invoice that will only be paid later, at a discount. The funder takes the risk and receives the full amount at maturity. |
| Duplicata escritural | The electronic version of the Brazilian duplicata (trade invoice), created under Law 13.775/2018 and recorded with authorized registry entities. |
