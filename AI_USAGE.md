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

## Levels of ownership (for the README and the interview)
- **Built and understood by me:**
- **AI-assisted, verified and explainable by me:**
- **Only studied so far:**
