# Review framework — task 630

**Date:** 2026-12-17
**Host task:** kanban/in-progress/630-brand-has-a-logo-for-dark-theme/
**Diff scope:** branch `task/630-brand-has-a-logo-for-dark-theme` vs `master` (3 commits). Product change is `bd25218da` (optional `BrandOptions.LogoSrcDark` and the three logo surfaces). Kitchen `review/` is untracked and is this review.
**Plan / brief:** `task.md` — optional dark-theme logo, theme pick with no first-paint flash, `/brand.json`, validator, `tw-brand`, brand sample, tests. Version stays `2.0.0-beta.42` (newest tag `v2.0.0-beta.41`).
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** implementer session `33315156-4072-4eeb-a880-8643b8730f6a` (work.md). Review oracle: Grok, print mode, this task-work review node.

## Budget (by-diff)

- Lines changed: 409
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` sections this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
