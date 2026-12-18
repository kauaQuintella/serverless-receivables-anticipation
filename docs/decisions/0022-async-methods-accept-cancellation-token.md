# ADR-0022: Async methods in Application accept an optional CancellationToken

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan sections 4 and 6; card #9

## Context
The Application layer defines async ports (`IRequestRepository`, `IRequestPublisher`) and use-case services (`CreateAnticipationRequestService`) that will later call AWS SDK operations (DynamoDB and SQS) in Infrastructure. Lambda invocations have a timeout and pass a `CancellationToken`, while unit tests should stay concise without extra boilerplate.

## Decision
We will add an optional `CancellationToken cancellationToken = default` parameter to `IRequestRepository.TryAddAsync`, `IRequestRepository.GetAsync`, `IRequestPublisher.PublishAsync`, and `CreateAnticipationRequestService.HandleAsync`.

## Options considered
1. **Optional `CancellationToken cancellationToken = default`** - standard .NET async practice; lets Infrastructure cancel AWS SDK calls cleanly on Lambda timeout; callers and tests can omit the argument. NSubstitute call matching needs `Arg.Any<CancellationToken>()` or default matching.
2. **Omit `CancellationToken` from ports and service** - shortest method signatures and simplest mocks; cannot forward cancellation to DynamoDB or SQS later without breaking the interfaces and existing tests.

## Consequences
- **Good:** Ready for real AWS SDK integration in cards 10–12 without changing Application signatures. Existing unit tests stay clean because the parameter has a default value.
- **Bad / trade-offs:** Slightly longer method signatures on interfaces and the service.
- **What we will need to watch:** Pass `cancellationToken` through every `await` in the service and adapters so cancellation is not silently dropped.

## Notes
Applies to card #9 and sets the convention for subsequent Application services and Infrastructure adapters.
