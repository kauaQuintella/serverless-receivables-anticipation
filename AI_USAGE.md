# AI usage log

One entry per card or per meaningful AI session. Be specific and honest.
The point is to show judgment: what AI produced, what I changed or rejected, and how I verified it.

## Tools used
| Tool | Used for |
|------|----------|
| Claude (chat) | learning, planning, design review |
| Claude Code | implementation from CLAUDE.md, spec, plan and tasks |
| | |

## Entries

### Template
    ### <date> - Card #<n> - <title>
    - **Tool:**
    - **What I asked:**
    - **What it produced:**
    - **What I changed or rejected, and why:**
    - **How I verified it:**
    - **What I learned (2 sentences, my own words):**
  
### 2026-12-17 - Card #7 - Money value object and DiscountCalculator (tests first)
- **Tool:** Antigravity (Gemini 4 Hydrogen (High))
- **What I asked:** Implement card #7 tests-first (`Money` and `DiscountCalculator`) following `AGENTS.md`, `constitution.md`, `spec.md`, `plan.md`, and ADRs `0001`–`0009`; propose options for `Money`'s C# type and record the chosen option as ADR-0010; verify with `dotnet build`, `dotnet test`, and 3 mutation checks.
- **What it produced:**
  - `docs/decisions/0010-money-as-readonly-record-struct.md` and index update in `docs/decisions/README.md`.
  - `tests/Domain.Tests/MoneyTests.cs` and `tests/Domain.Tests/DiscountCalculatorTests.cs` (written first).
  - `src/Domain/Money.cs` (`public readonly record struct Money` with get-only `Amount` and `MidpointRounding.AwayFromZero` rounding in the constructor).
  - `src/Domain/DiscountCalculator.cs` (`public static class DiscountCalculator` validating non-negative `daysToDue` and `monthlyRate`, multiplying before dividing by `30m`, and rounding once via `new Money(...)`).
- **What I changed or rejected, and why:** Confirmed the suggested `readonly record struct` option with an explicit constructor (so `with` expressions cannot bypass rounding) and added ADR-0010. *(Add any edits you make after reviewing the diff.)*
- **How I verified it:**
  - Confirmed tests failed to compile before implementation (`CS0246`/`CS0103`).
  - Ran `dotnet build --no-restore` (0 warnings, 0 errors) and `dotnet test --no-restore` (12/12 passed in `Domain.Tests`, 1/1 in `Application.Tests`).
  - Ran 3 single-bug mutations (`/ 30m` -> `/ 31m`, `AwayFromZero` -> `ToEven`, rounding removed), confirmed tests failed each time (5, 3, and 4 failures), reverted them, and re-ran build and tests.
  - Note: `--no-restore` was required inside the sandbox; run plain `dotnet test` locally before committing.
- **What I learned (2 sentences, my own words):** *(Fill in your 2 sentences before committing.)*

### 2026-12-17 - Card #8 - AnticipationRequest aggregate with validation rules and tests
- **Tool:** Antigravity
- **What I asked:** Implement card #8 tests-first (`AnticipationRequest`, `AnticipationStatus`, validation error type, and `DomainValidationException`) following `AGENTS.md`, `constitution.md`, `spec.md` (with BR-5), `plan.md`, and ADRs `0001`–`0015`; propose options for the validation error representation, record the chosen `ValidationError` enum as ADR-0016, and verify with `dotnet build`, `dotnet test`, and 5 mutation checks.
- **What it produced:**
  - `docs/decisions/0016-validation-error-is-an-enum.md` and index update in `docs/decisions/README.md`.
  - `tests/Domain.Tests/AnticipationRequestTests.cs` (written first, using fixed `DateOnly(2026, 12, 17)`).
  - `src/Domain/AnticipationStatus.cs`, `src/Domain/ValidationError.cs`, `src/Domain/DomainValidationException.cs`, and `src/Domain/AnticipationRequest.cs` (`MaxTermInDays = 180`, `Validate`, `Create`, `Process`, `Restore`).
- **What I changed or rejected, and why:** Confirmed Option A (`enum ValidationError`) with enum names joined by `", "` in `DomainValidationException.Message` so no presentation sentences live in the Domain layer. *(Review the diff and note any edits you make before committing.)*
- **How I verified it:**
  - Confirmed `AnticipationRequestTests` failed to compile before implementation (`CS0103`).
  - Ran `dotnet build --no-restore` (0 warnings, 0 errors) and `dotnet test --no-restore` (35/35 passed in `Domain.Tests`, 1/1 in `Application.Tests`).
  - Ran 5 single-bug mutations (`<` -> `<=`, `MaxTermInDays` `180` -> `181`, removed `Pending` check in `Process`, removed face value check, removed blank id checks); confirmed 4, 1, 3, 4, and 6 test failures respectively, then reverted each and re-ran build and tests.
  - Note: `--no-restore` was required inside the sandbox due to NuGet restore mutex access on `/run/user/1000`; run plain `dotnet test` locally before committing.
- **What I learned (2 sentences, my own words):** *(Fill in your 2 sentences before committing.)*

### 2026-12-18 - Card #9 - CreateAnticipationRequest service with idempotency (fake repository)
- **Tool:** Antigravity (Gemini 4 Hydrogen (High))
- **What I asked:** Implement card #9 tests-first (`CreateAnticipationRequestService`, ports, command, result, and options) following `AGENTS.md`, `constitution.md`, `spec.md`, `plan.md`, and ADRs `0001`–`0021`; propose and record ADRs `0022`–`0024` for open design choices (`CancellationToken`, command shape with `decimal FaceValue`, and result record with static factories); verify with `dotnet build`, `dotnet test`, and 5 mutation checks.
- **What it produced:**
  - `docs/decisions/0022-async-methods-accept-cancellation-token.md`, `docs/decisions/0023-create-command-carries-decimal-face-value.md`, `docs/decisions/0024-result-record-with-outcome-and-factory-methods.md`, and index entries in `docs/decisions/README.md`.
  - `tests/Application.Tests/CreateAnticipationRequestServiceTests.cs` (written first, replacing `UnitTest1.cs`, using `FakeClock`, `NSubstitute`, and `FluentAssertions`).
  - `src/Application/IClock.cs`, `IRequestRepository.cs`, `IRequestPublisher.cs`, `AnticipationOptions.cs`, `CreateAnticipationRequestCommand.cs`, `CreateAnticipationRequestResult.cs`, and `CreateAnticipationRequestService.cs`.
- **What I should review:** Check that `CreateAnticipationRequestService` reads `IClock.UtcNow` once, converts `decimal FaceValue` to `Money` and calls `AnticipationRequest.Validate` before `Create`, enforces atomic `TryAddAsync` -> `GetAsync` idempotency, saves before publishing, lets publisher/repository exceptions propagate, and throws `InvalidOperationException` if `GetAsync` returns `null` after `TryAddAsync` returns `false`.
- **How I verified it:**
  - Confirmed `CreateAnticipationRequestServiceTests` failed to compile (`CS0246`) before implementing `src/Application`.
  - Ran `dotnet build --no-restore` (0 warnings, 0 errors) and `dotnet test --no-restore` (`Domain.Tests`: 35/35 passed; `Application.Tests`: 19/19 passed).
  - Ran 5 single-bug mutations (skip pre-save validation, publish on duplicate, publish before save, return new request on duplicate, swallow publisher exception); confirmed 12, 1, 5, 1, and 1 test failures respectively, then reverted each and re-ran build and tests.
  - Note: `--no-restore` was required inside the sandbox due to NuGet restore mutex access on `/run/user/1000`; run plain `dotnet test` locally before committing.
- **What I learned (2 sentences, my own words):** *(Fill in your 2 sentences before committing.)*


### 2026-12-18 - Card #28 - ProcessAnticipationRequest service (fake repository)
- **Tool:** Antigravity
- **What I asked:** Implement card #28 tests-first (`ProcessAnticipationRequestService`, `IRequestRepository.TryUpdateStatusAsync`, command, and result) following `AGENTS.md`, `constitution.md`, `spec.md`, `plan.md`, and ADRs `0001`–`0027`; record the command and result shape decisions as ADRs `0028` and `0029`; verify with `dotnet build`, `dotnet test`, and 4 mutation checks.
- **What it produced:**
  - `docs/decisions/0028-process-result-record-with-outcome-and-factory-methods.md`, `docs/decisions/0029-process-command-is-a-sealed-record-with-ids.md`, and index entries (`0025`–`0029`) in `docs/decisions/README.md`.
  - `tests/Application.Tests/ProcessAnticipationRequestServiceTests.cs` (written first, using `NUnit`, `FluentAssertions`, `NSubstitute` for `IClock`, and an `InMemoryRequestRepository` that clones via `AnticipationRequest.Restore` and enforces `Pending` in `TryUpdateStatusAsync`).
  - `src/Application/IRequestRepository.cs` (`TryUpdateStatusAsync`), `ProcessAnticipationRequestCommand.cs`, `ProcessAnticipationRequestResult.cs`, and `ProcessAnticipationRequestService.cs`.
- **What I should review:** Check that `ProcessAnticipationRequestService` reads `_clock.UtcNow` once, throws `InvalidOperationException` when `GetAsync` returns `null`, returns `AlreadyProcessed` without saving when `Process(today)` returns `false`, calls `TryUpdateStatusAsync` and maps `false` to `AlreadyProcessed`, leaves `Discount` unchanged, and lets repository exceptions propagate. Also verify the ADRs (`0028`, `0029`) and `README.md` index entries.
- **How it verified it:**
  - Confirmed `ProcessAnticipationRequestServiceTests` failed to compile (`CS0246`/`CS0103`) before implementing `src/Application/`.
  - Ran `dotnet build --no-restore` (0 warnings, 0 errors) and `dotnet test --no-restore` (`Domain.Tests`: 35/35 passed; `Application.Tests`: 31/31 passed, including all 19 card #9 tests).
  - Ran 4 single-bug mutations (save when `Process` is `false`, ignore `false` from `TryUpdateStatusAsync`, save wrong status, swallow not-found); confirmed 3, 1, 1, and 1 failures respectively, then reverted each and re-ran build and tests.
  - Note: `--no-restore` was required inside the sandbox due to NuGet restore mutex access on `/run/user/1000`; run plain `dotnet test` locally before committing.
- **What I learned (2 sentences, my own words):** *(Fill in your 2 sentences before committing.)*

### 2026-12-19 - Card #11 & Issue #26 - Lambda handler for API Gateway and ValidationError messages
- **Tool:** Antigravity
- **What I asked:** Implement card #11 (`CreateAnticipationRequestHandler`, DTOs, Base64 decoding, strict body parsing) and issue #26 (`ValidationErrorMapper`) tests-first in a new `tests/Functions.Tests` project following ADRs `0001`–`0040`; record choices #1–#5 as ADRs `0041`–`0043`; verify with `dotnet build`, `dotnet test`, and 4 mutation checks; update docs (`docs/decisions/README.md`, `plan.md`, `AGENTS.md`).
- **What it produced:**
  - `docs/decisions/0041-register-lambda-serializer-attribute-now.md`, `0042-single-parameter-api-gateway-handler.md`, `0043-strict-jsondocument-request-body-parsing.md`, and updated `docs/decisions/README.md` (added `0030`–`0033`, pending placeholders for `0036`–`0040`, and `0041`–`0043`).
  - `tests/Functions.Tests/Functions.Tests.csproj` (added to `AnticipationService.slnx`) and `CreateAnticipationRequestHandlerTests.cs` (written first).
  - `src/Functions/Functions.csproj` (`Amazon.Lambda.APIGatewayEvents` `3.0.1`, `Amazon.Lambda.Core` `3.4.0`, `Amazon.Lambda.Serialization.SystemTextJson` `3.0.1`), `AnticipationRequestContracts.cs`, `ValidationErrorMapper.cs`, and `CreateAnticipationRequestHandler.cs`.
  - Updated `docs/specs/001-anticipation-request/plan.md` section 8 and `AGENTS.md` (`Repo layout` and `Progress`).
- **What I should review:** Review the `ValidationErrorMapper` and `InvalidRequestBody` message wording, the strict `JsonDocument` parsing rules in `CreateAnticipationRequestHandler`, the `[assembly: LambdaSerializer(...)]` attribute, ADRs `0041`–`0043`, and update the `0036`–`0040` links in `docs/decisions/README.md` after adding those files.
- **How it was verified:**
  - Restored `Amazon.Lambda.*` packages outside the sandbox (sandbox NuGet mutex error on `/run/user/1000`).
  - Confirmed `tests/Functions.Tests` failed to compile (`CS0246`) before implementing `src/Functions`.
  - Ran `dotnet build --no-restore` (0 warnings, 0 errors) and `dotnet test --no-restore` (`Domain.Tests`: 35/35, `Application.Tests`: 31/31, `Functions.Tests`: 22/22 passed).
  - Ran 4 single-bug mutations: (a) swap `201`/`200` (4 failed), (b) return `200` for `Invalid` (7 failed), (c) remove Base64 decoding (1 failed), (d) call service on invalid body (caught gap, added `_clock.DidNotReceive().UtcNow`, then 8 failed). Reverted all and re-ran `Functions.Tests` (22/22 passed).
- **What was NOT verified:**
  - `Infrastructure.Tests` (0/13 ran due to `Connection refused (localhost:8000)`; DynamoDB Local was not running in the sandbox).
  - Actual AWS Lambda runtime invocation / `sam local invoke` (comes in card #13).
  - Plain `dotnet test` (with restore) should be run locally with DynamoDB Local up before committing.
- **What I learned (2 sentences, my own words):** *(Fill in your 2 sentences before committing.)*

## Levels of ownership (for the README and the interview)
- **Built and understood by me:**
- **AI-assisted, verified and explainable by me:**
- **Only studied so far:**
