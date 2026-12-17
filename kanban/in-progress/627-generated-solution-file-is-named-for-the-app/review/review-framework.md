# Review framework

## Budget (by-diff)

- Lines changed: 319
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Framework (review oracle)

**Date:** 2026-12-17
**Host task:** kanban/in-progress/627-generated-solution-file-is-named-for-the-app/
**Diff scope:** branch `task/627-generated-solution-file-is-named-for-the-app` vs master (e537aa03a..a5cb29fd3, product commit 8d2c9418a)
**Plan / brief:** `task.md` (name the generated solution `<appNameKebab>.slnx`, every shipped reference follows, template repo keeps `timewarp-architecture.slnx`)
**Effort:** 2 (by-diff budget), roster general only
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Opus 5.5 (claude-opus-5-5), ganda task work print mode

### Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit; Status starts as open
- Apply the `tw-review-standards` Evidence policy and Review rubric
- Read the diff, its call sites, and the `## Results` / `### How to validate` record in `work.md`
- No full build, full test run, audit, or hooks; those belong to the implementer's record, the host audit node, and CI
- Prior rounds are immutable; new work goes in `round-(N+1)/`
