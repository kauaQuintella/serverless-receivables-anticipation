# ADR-0042: API Gateway handler takes only the request event

- **Status:** Accepted
- **Date:** 2026-12-19
- **Related:** ADR-0036, ADR-0038; card #11

## Context
In AWS Lambda for .NET, a handler method can take either one parameter (`request`) or two parameters (`request, ILambdaContext context`). Card #11 does not use logging, request IDs, or remaining execution time from `ILambdaContext`.

## Decision
We will define the handler method as `public Task<APIGatewayHttpApiV2ProxyResponse> HandleAsync(APIGatewayHttpApiV2ProxyRequest request)`, without an `ILambdaContext` parameter.

## Options considered
1. **Single parameter (`request` only)** - valid in AWS Lambda .NET; no unused parameter in the handler or in every unit test; easy to add `ILambdaContext` later if logging uses it.
2. **Two parameters (`request, ILambdaContext context`)** - matches classic Lambda samples; forces every test to pass a fake or unused `ILambdaContext` for no benefit today.

## Consequences
- **Good:** Cleaner method signature and simpler unit tests.
- **Bad / trade-offs:** If a future card (such as structured logging) needs the AWS request ID, the method signature and test calls will be updated.
- **What we will need to watch:** Keep `Amazon.Lambda.Core` referenced for the `LambdaSerializer` attribute (ADR-0041).

## Notes
No business or infrastructure behavior changes between the two signatures.
