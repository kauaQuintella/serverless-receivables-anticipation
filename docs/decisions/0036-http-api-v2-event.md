# ADR-0036: The handler uses the HTTP API (payload format v2) event

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** plan sections 1, 2 and 9; card #11

## Context
The create Lambda is called through API Gateway. API Gateway has two kinds of API, and each sends a different event shape to Lambda. The choice decides the types used by the handler and the resources in the SAM template (card 13).

## Decision
We will use an API Gateway **HTTP API** with the **v2 payload**. The handler receives `APIGatewayHttpApiV2ProxyRequest` and returns `APIGatewayHttpApiV2ProxyResponse`.

## Options considered
1. **HTTP API, payload v2** - simpler and cheaper; a short SAM definition; it has all we need for one POST route.
2. **REST API, payload v1 (`APIGatewayProxyRequest`)** - more features (API keys, usage plans, request validation); more configuration, and none of those features is needed for the MVP.

## Consequences
- **Good:** Fewer lines in the template and in the handler. A smaller cost if the service is deployed.
- **Bad / trade-offs:** No built-in API keys or usage plans. Header names arrive in lower case.
- **What we will need to watch:** The SAM template (card 13) must define an `HttpApi` event, not an `Api` event, so the payload version matches the handler.

## Notes
Authentication is out of scope (Cognito is listed as study only).
