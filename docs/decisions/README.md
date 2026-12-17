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
| ADR | Title | Status |
|-----|-------|--------|
| | | |
