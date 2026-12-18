# ADR-0023: CreateAnticipationRequestCommand carries decimal FaceValue

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec FR-1, BR-5; plan sections 4 and 6; ADR-0010, ADR-0015; card #9

## Context
`CreateAnticipationRequestService` needs `sellerId`, `receivableId`, `faceValue`, and `dueDate` from its caller (such as the API Gateway Lambda handler in card 11 or unit tests). We need to decide whether to bundle these inputs into a command record or pass them as separate parameters, and whether `FaceValue` on the boundary is `decimal` or `Money`.

## Decision
We will pass a `public sealed record CreateAnticipationRequestCommand(string? SellerId, string? ReceivableId, decimal FaceValue, DateOnly DueDate)` to `CreateAnticipationRequestService.HandleAsync`. The service converts `command.FaceValue` into `new Money(command.FaceValue)` before calling Domain validation and creation.

## Options considered
1. **Command record with `decimal FaceValue`** - keeps the service method signature stable if fields change later; `string?` allows null/blank ids to reach BR-5 validation; `decimal` keeps outer callers (like the HTTP handler) from having to construct `Money` directly.
2. **Command record with `Money FaceValue`** - strongly typed money at the Application boundary; forces every caller and test to instantiate `Money` before calling the service.
3. **Individual parameters on `HandleAsync`** - one fewer type; creates a 4–5 parameter method that breaks all callers whenever a field is added.

## Consequences
- **Good:** Clean, immutable input contract; `decimal` preserves precision (no floating point) while keeping callers simple.
- **Bad / trade-offs:** One extra record type (`CreateAnticipationRequestCommand`), and the `decimal` to `Money` conversion (including 2-decimal rounding) happens inside the service.
- **What we will need to watch:** Never use `double` or `float` in DTOs or commands; keep `decimal` all the way from the HTTP request to `Money`.

## Notes
`SellerId` and `ReceivableId` are nullable (`string?`) on the command so missing JSON fields still flow through `AnticipationRequest.Validate` (BR-5).
