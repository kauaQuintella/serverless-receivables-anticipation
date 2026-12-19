# ADR-0039: Unexpected errors propagate out of the handler

- **Status:** Accepted
- **Date:** 2026-12-18
- **Related:** spec section 8; plan section 7; ADR-0019, ADR-0026; card #11

## Context
Storage or queue failures are unexpected: the service lets them propagate (ADR-0019). The handler must decide what the client sees when that happens.

## Decision
We will not catch unexpected exceptions in the handler. The exception leaves the function, Lambda logs it, and API Gateway returns a generic 500 response.

## Options considered
1. **Let the exception propagate** - the least code; no internal details reach the client; the failure appears in the Lambda logs and metrics; the 500 body is generic text from API Gateway.
2. **Catch it and return our own 500 JSON** - a friendlier and consistent body; one more code path and test, and the risk of hiding the real error if we forget to log it.

## Consequences
- **Good:** Nothing is hidden, and there is little to maintain.
- **Bad / trade-offs:** The 500 body does not follow our error format.
- **What we will need to watch:** If the request was saved but the queue failed, it stays PENDING (ADR-0019). Document this in the README. Clients should treat any 5xx as "try again or ask support".

## Notes
Only expected, business-level problems are returned as 400 responses with our error format.
