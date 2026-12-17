# Review framework

## Budget (by-diff)

- Lines changed: 194
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope (round 1)

- **Date:** 2026-12-17
- **Host task:** kanban/in-progress/624-first-paint-playwright-test-binds-its-shell-metrics/
- **Diff scope:** branch `task/624-first-paint-playwright-test-binds-its-shell` vs `master` (product file: `tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`)
- **Plan / brief:** `task.md`; `work.md` `## Goal (implementer restatement)` and `## Results`
- **Reviewer roster:** general (claude-opus-5-5)

## Scope (round 2)

- **Date:** 2026-12-17
- **Diff scope:** fix delta `35b95085a` (plus kanban commit `81009c67d`) on the same test file
- **Effort:** 2, roster general (claude-opus-5-5)
- **Output:** `review/round-2/general.md`, `review/round-2/merged.md`

## Scope (round 3)

- **Date:** 2026-12-17
- **Diff scope:** fix delta `1aacd4cc7` (plus kanban commit `674a4ced6`) on the same test file
- **Effort:** 1, roster general (claude-opus-5-5)
- **Output:** `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`

## Ground rules

- Reviewers do not edit product code. They write only under `review/round-N/`.
- Severity is bug, suggestion, or nit. Every finding starts with Status open.
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**.
- Do not re-run a full build, a full test run, an audit, or the hooks. Read the recorded `## Results` and `### How to validate`.
- Prior rounds are immutable. New work goes in `round-(N+1)/`.
