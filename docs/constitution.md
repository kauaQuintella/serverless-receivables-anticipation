# Project Constitution

The non-negotiable principles of this project. This file is the human source of truth.
`AGENTS.md` is the short version for AI tools; keep the two consistent. Change this file only through an ADR (see `docs/decisions/`).

## 1. Purpose
A small serverless service for receivables-anticipation requests, built with spec-driven development, a Kanban board and AI assistance. The goal is learning and a clear engineering process, not feature count.

## 2. Principles
1. **Spec before code.** No implementation without an agreed spec and plan. If code and spec disagree, fix the spec first.
2. **Tests first for logic.** Write the failing test, then make it pass.
3. **Small steps.** One card at a time, inside its timebox. Commit when tests are green.
4. **Understand every line.** If I cannot explain it, it does not ship.
5. **Keep the domain pure.** No cloud SDK, no I/O inside the domain layer.
6. **Free and reproducible.** No paid service required. `docker compose up --build` must run everything needed to verify the project.
7. **Honest scope.** Say clearly what is built, what AI helped with, and what is only studied.

## 3. Architecture rules
- Layers: Domain <- Application <- Infrastructure <- Functions. Dependencies point inward only.
- Application defines interfaces; Infrastructure implements them (ports and adapters).
- Use `decimal` for money. Inject the clock. Handlers stay thin.
- Writes are idempotent. Message handling assumes at-least-once delivery.

## 4. Working agreements
- Board columns: Backlog, Ready, In Progress, In Review, Done. WIP limit: 2 in progress, 1 in review.
- Branch: `card/<issue-number>-short-slug`. Commit messages end with `(#<issue-number>)`.
- One PR per card, with `Closes #<issue-number>`.
- Re-plan the board at every block change.

## 5. AI usage rules
- Plan first, then implement; review the plan with a second tool when it is non-trivial.
- Review every diff and run the tests myself before accepting.
- Reject changes that break the layering rules, and record why in `docs/AI_USAGE.md`.
- Never paste secrets or real account ids. Least-privilege IAM only.

## 6. Definition of Ready
A card has a goal, acceptance criteria and a timebox of 2 hours or less.

## 7. Definition of Done
Tests pass, PR merged, docs updated if needed, `docs/AI_USAGE.md` entry added, and I can explain it without looking at the code.
