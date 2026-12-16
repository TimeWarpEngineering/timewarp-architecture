# Review framework — task 622

**Date:** 2026-12-16
**Host task:** kanban/in-progress/622-generated-apps-get-their-own-user-secrets-id-values/
**Diff scope:** branch `task/622-generated-apps-get-their-own-user-secrets-id` vs merge-base `3d986c599` (4 commits, 446 lines). Product change is `106dbd8f7` plus the audit version bump `13e597a9e`.
**Plan / brief:** `task.md` — each generated app gets its own `UserSecretsId` values, other literals of those ids follow, the template repo keeps its ids, and a generation test fails when a generated id equals the template's.
**Effort:** 2 (by-diff; general only)
**Reviewer roster:** general
**Session IDs:** review oracle (grok), no vendor session id on this launch. Implementer session `decf7c40-8fdc-453e-a25c-04455af1d968` (claude).

## Budget (by-diff)

- Lines changed: 446
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
