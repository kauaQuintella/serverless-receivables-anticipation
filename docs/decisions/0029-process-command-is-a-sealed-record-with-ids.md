# ADR-0029: ProcessAnticipationRequestCommand is a positional sealed record with ids

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan flow 3; ADR-0020, ADR-0023; card #28

## Context
`ProcessAnticipationRequestService.HandleAsync` receives `sellerId` and `receivableId` from the SQS handler (ADR-0020). We need to decide the C# input shape for the service: a positional sealed record matching `CreateAnticipationRequestCommand` (ADR-0023), a sealed record with a private constructor and static factory matching ADR-0024, or plain method parameters.

## Decision
We will define `public sealed record ProcessAnticipationRequestCommand(string SellerId, string ReceivableId)` and pass it to `ProcessAnticipationRequestService.HandleAsync`.

## Options considered
1. **Positional sealed record `ProcessAnticipationRequestCommand(string SellerId, string ReceivableId)` (chosen)** - concise, immutable, consistent with `CreateAnticipationRequestCommand` (ADR-0023), and easy to extend later without breaking `HandleAsync` callers.
2. **Sealed record with private constructor and static factory** - mirrors the ADR-0024 result pattern; adds boilerplate for a simple two-field input DTO that has no invalid state combinations to guard against.
3. **Separate `(string sellerId, string receivableId)` parameters on `HandleAsync`** - one fewer type; breaks consistency with `CreateAnticipationRequestService.HandleAsync`.

## Consequences
- **Good:** Consistent command-based `HandleAsync` signature across both Application services.
- **Bad / trade-offs:** One extra small record type to maintain.
- **What we will need to watch:** Keep only `SellerId` and `ReceivableId` on the command so storage stays the single source of truth (ADR-0020).

## Notes
Unlike `CreateAnticipationRequestCommand` (ADR-0023), `SellerId` and `ReceivableId` are non-nullable `string` because the queue message carries an already-validated request key.
