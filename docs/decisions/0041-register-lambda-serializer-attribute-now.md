# ADR-0041: Register LambdaSerializer attribute in Functions now

- **Status:** Accepted
- **Date:** 2026-12-19
- **Related:** ADR-0036, ADR-0038; card #11

## Context
AWS Lambda for .NET needs an assembly-level `LambdaSerializer` attribute to convert the outer API Gateway event JSON (`APIGatewayHttpApiV2ProxyRequest` and `APIGatewayHttpApiV2ProxyResponse`) to and from C# objects at runtime. Unit tests call the handler directly in C#, so they do not execute this attribute.

## Decision
We will add `[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]` to `src/Functions` now, together with the `Amazon.Lambda.Serialization.SystemTextJson` package.

## Options considered
1. **Defer the attribute to card #12 or #13** - keeps card #11 strictly minimal; risks forgetting it later and hitting a runtime error (`No serializer has been registered`) when deploying or running `sam local invoke`.
2. **Add the attribute now** - one extra line and one already-approved NuGet package; guarantees the `Functions` assembly is ready for the AWS Lambda runtime from the start.

## Consequences
- **Good:** The `Functions` DLL cannot fail at deploy time from a missing serializer attribute.
- **Bad / trade-offs:** `Amazon.Lambda.Serialization.SystemTextJson` is referenced before unit tests or local invokes actually execute it.
- **What we will need to watch:** This serializer only handles the outer API Gateway event object; the inner `request.Body` string is still parsed explicitly (ADR-0043).

## Notes
Chosen by the owner over deferring to card #12/#13 so it cannot be forgotten during deployment wiring.
